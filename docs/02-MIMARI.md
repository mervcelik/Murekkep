# 02 — Mimari

## 1. Genel görünüm

```
┌──────────────┐   HTTPS/JSON    ┌──────────────────────────────┐     ┌────────┐
│ React (web)  │ ──────────────▶ │ ASP.NET Core API  /api/v1    │ ──▶ │ MSSQL  │
│ Mobil (ileri)│ ──────────────▶ │  + Hangfire (arka plan işleri)│     └────────┘
└──────────────┘                 │  + Dosya deposu (IFileStorage)│ ──▶ Disk (ileride bulut)
                                 │  + SMTP (şirketin kendi)      │ ──▶ Şirket mail sunucusu
                                 └──────────────────────────────┘
```

- Tek API hem web hem mobil için. Sunucu tarafında oturum (session) yok; kimlik JWT ile.
- Tek veritabanı, **paylaşımlı şema + `CompanyId` ile kiracı ayrımı**.

## 2. Backend çözüm yapısı (K-029)

İki ana klasör vardır: **`core/`** hiçbir projeye özgü olmayan, başka projelerde de kullanılabilecek parçaları; **`Murekkep/`** bu projenin katmanlarını içerir.

```
Murekkep.slnx
src/
  core/
    Core.Domain/                     EF Core'a bağımlı OLMAYAN temel tipler
      Entities/                      Entity<TId> (Id, CreatedAt/By, UpdatedAt/By, DeletedAt),
                                     IAuditable, ISoftDelete
      ValueObjects/                  ValueObject temel sınıfı
    Core.Application/
      Pipelines/                     Validation, Logging, Transaction (ITransactionalRequest),
                                     Caching + CacheRemoving (ICachableRequest), Performance
      Requests/ Responses/           PageRequest, GetListResponse<T>, Paginate
      Rules/                         BaseBusinessRules
    Core.CrossCuttingConcerns/
      Exceptions/                    BusinessException, ValidationException, NotFoundException,
                                     AuthorizationException; ExceptionMiddleware → ProblemDetails + errorCode
      Logging/                       Serilog yapılandırma yardımcıları, LogDetail
    Core.Mailing/
      IMailService                   SendAsync(SmtpSettings, MailMessage) — SMTP ayarı HER ÇAĞRIDA
                                     parametre olarak gelir (şirket SMTP'si ve sistem SMTP'si için)
      MailKit/                       MailKitMailService
      Models/                        MailMessage (to/cc/bcc, konu, HTML gövde, ekler), SmtpSettings
    Core.Security/
      JWT/                           ITokenHelper, JwtHelper, TokenOptions, AccessToken
      RefreshTokens/                 RefreshTokenGenerator (rastgele değer + SHA-256 özet), rotasyon yardımcıları
      Hashing/                       PasswordHasher (PBKDF2)
      Encryption/                    SecurityKeyHelper, SigningCredentialsHelper
      Extensions/                    ClaimsPrincipal ve Claim yardımcıları
    Core.Persistence/
      Repositories/                  IAsyncRepository<TEntity, TId>, EfRepositoryBase<TEntity, TId, TContext>
                                     (soft delete, AsNoTracking, include desteği)
      Paging/                        IPaginate<T>, sayfalama uzantıları
      Dynamic/                       DynamicQuery (filtre + sıralama), ToDynamic uzantısı
    Core.Test/ (isteğe bağlı)        test yardımcıları
  Murekkep/
    Murekkep.Domain/
      Entities/                      Company, User, RefreshToken, PasswordResetToken, Cari, Invoice, InvoiceLine,
                                     InvoiceNote, CariTransaction, Cheque, PromissoryNote, CarryOver,
                                     MailSettings, MailTemplate, MailLog, StoredFile, ExportJob
      ValueObjects/                  Money, TaxNumber (VKN/TCKN), Email
      Enums/                         InvoiceDirection, InvoiceKind, TransactionType, DebitCredit,
                                     PaymentMethod, Role, CarryOverSource, CurrencyCode
      Common/                        ITenantEntity
    Murekkep.Application/
      Features/<Özellik>/
        Commands/<İşAdı>/            {İşAdı}Command.cs (+ Handler iç sınıf), Validator, Response
        Queries/<İşAdı>/             ...
        Rules/                       {Özellik}BusinessRules : BaseBusinessRules
        Profiles/                    AutoMapper profilleri
        Constants/                   {Özellik}Messages, izin matrisi yok → roller sabit (K-032)
      Services/
        Repositories/                ICariRepository : IAsyncRepository<Cari, Guid>, IInvoiceRepository ...
        ReadServices/                IReportReadService, IStatementReadService (raporlar için, §2.2)
        Abstractions/                ICurrentUser, TimeProvider (.NET yerleşik; testte FakeTimeProvider), IFileStorage, IPdfGenerator,
                                     ISecretProtector, IExchangeRateProvider, IInvoiceXmlParser,
                                     ICariExcelParser, IBackgroundJobScheduler
      ApplicationServiceRegistration.cs
    Murekkep.Persistence/
      Contexts/                      AppDbContext (global query filter: tenant + soft delete)
      EntityConfigurations/          IEntityTypeConfiguration sınıfları
      Interceptors/                  AuditInterceptor, TenantInterceptor
      Repositories/                  CariRepository : EfRepositoryBase<Cari, Guid, AppDbContext>, ...
      ReadServices/                  ReportReadService (EF projeksiyonları, AsNoTracking)
      Migrations/  Seed/
      PersistenceServiceRegistration.cs
    Murekkep.Infrastructure/
      Pdf/                           QuestPDF belgeleri (CariStatementDocument). Fatura PDF'i üretilmez (K-024)
      Email/                         CompanyMailSender (şirket SMTP), SystemMailSender (uygulama SMTP),
                                     TemplateRenderer — ikisi de Core.Mailing'i kullanır
      Storage/                       LocalFileStorage
      Imports/                       UblTrInvoiceParser, ClosedXmlCariParser
      Jobs/                          Hangfire kurulumu, ExportZipJob, SendMailJob, CleanupJob
      Security/                      DataProtectionSecretProtector, CurrentUser, SessionValidator
      InfrastructureServiceRegistration.cs
    Murekkep.WebAPI/
      Controllers/v1/                ince; sadece mediator.Send
      Middleware/                    SessionValidationMiddleware (security stamp, şirket aktif mi)
      Authorization/                 Politikalar: CompanyUser, SystemAdmin
      Program.cs
tests/
  Core.UnitTests/                    Core paketlerinin kendi testleri (JWT, hashing, repository, paging)
  Murekkep.Domain.UnitTests/          (ilk domain kuralıyla birlikte, Faz 1)
  Murekkep.Application.UnitTests/
  Murekkep.WebAPI.IntegrationTests/ WebApplicationFactory + Testcontainers MSSQL + Respawn
  Murekkep.ArchitectureTests/       NetArchTest ile katman kuralları
web/                                  React uygulaması
docker-compose.yml                    mssql (geliştirme)
```

### 2.1 Core'a ne girer, ne girmez

**Core'a girer:** Herhangi bir projede aynen kullanılabilecek, Murekkep kavramı içermeyen kod: JWT üretimi/doğrulama, refresh token üretimi ve özetleme, şifre hash'leme, generic repository, sayfalama, dinamik sorgu, pipeline'lar, exception tipleri ve middleware, SMTP ile mail gönderme.

**Core'a girmez (Murekkep katmanlarında kalır):**
- Çok kiracılık (`CompanyId`, tenant filtresi) → `Murekkep.Domain` + `Murekkep.Persistence`
- Roller (CompanyUser/SystemAdmin) ve politikalar → `Murekkep.WebAPI` / `Application`. **Core.Security'de `OperationClaim`/`UserOperationClaim` izin modeli yoktur** (izin matrisi istenmedi; K-032)
- `User`, `RefreshToken` entity'leri → `Murekkep.Domain` (tenant ve security stamp alanları olduğu için)
- Mail şablonları, yer tutucular, şirket SMTP ayarlarının okunması → `Murekkep.Infrastructure`
- Devir, bakiye, para hesaplamaları → `Murekkep.Domain` / `Application`

Core projeleri **aynı repo içinde proje referansıyla** kullanılır; NuGet paketi yapılmaz (ileride gerekirse paketlenir). Core'a bir şey eklerken sorulacak soru: "Bu kod başka bir projede değiştirilmeden çalışır mı?" Cevap hayırsa Murekkep'ye aittir.

### 2.2 Veri erişimi (K-030)

- Yazma ve basit okuma işlemleri **generic repository** ile: `IAsyncRepository<TEntity, TId>` (Core.Persistence) → projeye özel arayüz `ICariRepository` (Application) → uygulaması `CariRepository : EfRepositoryBase<...>` (Persistence). Özel sorgu gerekirse projeye özel arayüze metot eklenir.
- **Raporlar, ekstre ve birim fiyat araması** repository'yi zorlamaz: `IReportReadService` / `IStatementReadService` gibi **okuma servisleri** (arayüz Application'da, uygulama Persistence'ta) EF projeksiyonları ve `AsNoTracking` ile doğrudan DTO döner.
- Birden fazla kaydı birlikte değiştiren işlemler (fatura + cari hareketi, Excel toplu cari kaydı, devir) `ITransactionalRequest` ile işaretlenir; `TransactionScopeBehavior` hepsini tek transaction'da çalıştırır.
- Tenant ve soft delete filtreleri `AppDbContext`'te global query filter olarak durur; repository'ler bu filtreleri otomatik uygular. `IgnoreQueryFilters()` sadece Admin ve Job kodunda kullanılır.

### 2.3 Katman kuralları (mimari testleriyle zorlanır)

| Proje | Bağımlı olabileceği projeler |
|---|---|
| `Core.Domain` | hiçbiri |
| `Core.CrossCuttingConcerns` | hiçbiri (sadece Serilog, ASP.NET Core abstractions) |
| `Core.Application` | `Core.CrossCuttingConcerns`, `Core.Persistence` (sayfalama tipleri) |
| `Core.Persistence` | `Core.Domain` |
| `Core.Security`, `Core.Mailing` | `Core.CrossCuttingConcerns` |
| `Murekkep.Domain` | `Core.Domain` — **EF Core'a bağımlı değil** |
| `Murekkep.Application` | `Murekkep.Domain`, Core paketleri — `Murekkep.Persistence/Infrastructure/WebAPI`'ye bağımlı değil |
| `Murekkep.Persistence` | `Murekkep.Application`, `Murekkep.Domain`, `Core.Persistence` |
| `Murekkep.Infrastructure` | `Murekkep.Application`, `Murekkep.Domain`, Core paketleri |
| `Murekkep.WebAPI` | hepsi; ama controller'lar Persistence/Infrastructure sınıflarını doğrudan kullanmaz |

**En önemli kural:** Hiçbir `Core.*` projesi hiçbir `Murekkep.*` projesine referans veremez.

Not: `Application` → `Core.Persistence` bağımlılığı (repository arayüzleri için) bu kalıbın bilinçli bir ödünüdür; Application dolaylı olarak EF Core tiplerini (`IQueryable`, include ifadeleri) görür. Handler'lar yine de `DbContext` kullanmaz.

### 2.4 MediatR pipeline sırası
`Logging → Performance → Validation → Caching/CacheRemoving → Transaction → Handler`
(Hatalar pipeline'da değil, `Core.CrossCuttingConcerns` içindeki `ExceptionMiddleware`'de `ProblemDetails`'a çevrilir.)

## 3. Kimlik doğrulama ve token güvenliği

"Token kontrolleri önemli" maddesi için tasarım:

| Konu | Karar |
|---|---|
| Access token | JWT, HS256 (anahtar ortam değişkeninden, ≥ 256 bit), **15 dk** ömür. Claim'ler: `sub` (userId), `cid` (companyId), `role`, `sstamp` (security stamp), `jti` |
| Refresh token | 64 bayt rastgele değer; veritabanında **SHA-256 özeti** saklanır. Ömür 14 gün (kayan). Her kullanımda **rotasyon** (eskisi iptal, yenisi verilir) |
| Tekrar kullanım tespiti | İptal edilmiş bir refresh token tekrar gelirse aynı "token ailesinin" tamamı iptal edilir (çalınma şüphesi) |
| Web'de saklama | Access token sadece Redux belleğinde. Refresh token **httpOnly + Secure + SameSite=Strict** cookie, `Path=/api/v1/auth` |
| Mobilde saklama | Refresh token istek/yanıt gövdesinde; mobil uygulama güvenli depoda (Keychain/Keystore) tutar. İstemci tipi `X-Client-Type: web|mobile` başlığıyla belirtilir |
| Sayfa yenileme | Uygulama açılışında `POST /auth/refresh` ile yeni access token alınır |
| CSRF | Refresh uç noktası cookie kullandığı için `SameSite=Strict` + zorunlu özel başlık (`X-Requested-With`) |
| Doğrulama | `ValidateIssuer/Audience/Lifetime/IssuerSigningKey = true`, `ClockSkew = 30 sn` |
| Anında iptal | Her istekte `SessionValidationMiddleware` token'daki `sstamp` ile kullanıcının güncel security stamp'ini karşılaştırır (bellek önbelleği, değişince önbellek temizlenir). Farklıysa `401` |
| Security stamp ne zaman değişir | Şifre değişikliği/sıfırlama (kullanıcı veya admin), kullanıcı pasifleştirme. Şirket pasifleştirilince middleware şirketin aktifliğini de kontrol eder |
| Çoklu oturum | Aynı kullanıcı birden fazla cihazda aynı anda oturum açabilir (tek oturum kuralı yok — K-031) |
| Şifre | ASP.NET Core `PasswordHasher<T>` (PBKDF2). En az 8 karakter, harf + rakam |
| Brute force | `/auth/login` ve `/auth/refresh` için IP + e-posta bazlı rate limiting (ASP.NET Core RateLimiter) |
| Çıkış | `POST /auth/logout` refresh token'ı iptal eder, cookie'yi siler |

### Yetkilendirme
- İki rol, iki politika: `CompanyUser` (şirket uç noktaları) ve `SystemAdmin` (`/api/v1/admin/*`). SystemAdmin şirket uç noktalarına erişemez; şirket kullanıcıları admin uçlarına erişemez.
- Şirket içinde rol ayrımı yoktur; şirketin tüm kullanıcıları şirketin tüm işlemlerini yapar (K-032).
- Plan, özellik kapısı ve kullanıcı limiti yoktur (K-031). SystemAdmin token'ında `cid` claim'i bulunmaz.

## 4. Çok kiracılık (multi-tenancy)

- Kiracı verisi taşıyan her entity `ITenantEntity { Guid CompanyId }` uygular.
- `AppDbContext` içinde her `ITenantEntity` için global query filter: `e => e.CompanyId == _currentUser.CompanyId`.
- `TenantInterceptor` yeni kayıtlarda `CompanyId`'yi token'dan atar; mevcut kaydın `CompanyId`'si değiştirilmeye çalışılırsa hata fırlatır.
- **CompanyId hiçbir DTO'da istemciden alınmaz.**
- Başka şirketin kaydına erişim `404` döner (varlığı sızdırılmaz).
- Hangfire işleri gibi kullanıcısız bağlamlarda `ICurrentUser` yerine açıkça kiracı verilir; filtre bypass'ı sadece `IgnoreQueryFilters()` ile ve sadece Admin/Job kodunda yapılır (mimari testi ile kontrol).

## 5. Para, KDV ve döviz alanları

Kullanıcı kararı (K-033): **kur dönüşümü yoktur, tüm faturalar ve hareketler TL'dir.** Döviz alanları veritabanında durur ama kullanılmaz; ileride döviz gerekirse şema değişmeden açılabilir. TRY dışı para birimli e-Arşiv XML'i "Sadece TL faturalar desteklenir" hatasıyla reddedilir. Arayüzde para birimi/kur alanı gösterilmez.

- `Money` value object: `Amount (decimal)`, `Currency (CurrencyCode)`. Farklı para birimleriyle toplama hata fırlatır.
- Her parasal kayıtta (fatura, hareket, devir) üç alan bulunur:
  - `Currency` (v1'de her zaman `TRY`)
  - `ExchangeRate` (`decimal(18,6)`, v1'de `1`)
  - `Amount` (belge para biriminde) ve `AmountTry` (TL karşılığı)
- Bakiye, ekstre, devir ve raporlar **v1'de `AmountTry`** üzerinden hesaplanır. Döviz eklendiğinde döviz bazlı ekstre `Amount` + `Currency` ile hesaplanır; şema değişmez.
- `Cari.Currency` alanı vardır (varsayılan `TRY`), ileride dövizli cari için.
- `IExchangeRateProvider` arayüzü tanımlıdır; v1'de sadece `TRY → 1` dönen sahte uygulama vardır. İleride TCMB uygulaması eklenir.
- Kur farkı ileride **Borç/Alacak Dekontu** hareket türüyle kaydedilir (yeni tür gerekmez).
- Kolon tipleri: tutarlar `decimal(18,2)`, miktar ve birim fiyat `decimal(18,4)`, kur `decimal(18,6)`.
- Hesaplama: satır net = miktar × birim fiyat − iskonto → 2 haneye yuvarla; KDV = satır net × oran → 2 haneye yuvarla; toplamlar yuvarlanmış satırların toplamı. Yuvarlama `AwayFromZero`.
- XML'den gelen toplam ile hesaplanan toplam arasında 0,01 TL'den fazla fark varsa formda uyarı gösterilir.

## 6. Cari hareket modeli

- Tek tablo: `CariTransactions` — her hareketin ortak alanları (CariId, Type, Date, DueDate, DocumentNo, Description, DebitCredit, Amount, AmountTry, Currency, ExchangeRate, SourceType, SourceId).
- Fatura kaydedilince faturaya bağlı **tek** hareket oluşturulur (`SourceType=Invoice`). Çek/senet detayları kendi tablolarında, hareketle 1-1 bağlıdır.
- Bakiye hesaplaması her zaman hareketlerden yapılır (cari kartında bakiye kolonu tutulmaz; gerekirse ileride okuma modeli eklenir).
- İndeks: `(CompanyId, CariId, Date)`.
- Fatura/hareket silme: **soft delete** önerilir (Faz 3'te sorulacak); silinen kayıt bakiyeye girmez.

## 7. Devir tasarımı

- `CarryOver`: CompanyId, CariId, Year (devrin açılış yılı, ör. 2027), Amount/AmountTry, DebitCredit, Source (`Calculated` | `Manual`), IsStale, CalculatedAt.
- Ekstre(Y) = Devir(Y) + Y yılı hareketleri.
- Y−1 veya öncesine tarihli bir hareket eklenir/değişir/silinirse `TransactionChangedEvent` → Y ve sonraki yılların `Calculated` devirleri `IsStale = true` olur.
- Yeniden hesaplama Y'den başlayıp devir kaydı olan son yıla kadar zincirleme ilerler.
- `Manual` devirlerin üzerine yazmak kullanıcı onayı gerektirir.
- Eşzamanlılık: aynı şirket için aynı anda tek devir işlemi (`sp_getapplock` veya kilit tablosu).
- Devir **sadece kullanıcı tetikleyince** çalışır (K-036); zamanlanmış devir işi yoktur. İşlem senkron çalışır (tek transaction); çok büyük şirketlerde süre uzarsa Hangfire'a taşınabilir.

## 8. Dosya depolama

Kullanıcı kararı: sunucu diski, soyutlanmış.

- `IFileStorage`: `SaveAsync`, `OpenReadAsync`, `DeleteAsync`, `ExistsAsync`. v1: `LocalFileStorage` (kök klasör yapılandırmadan).
- Klasör yapısı: `{root}/{companyId}/{yil}/{tur}/{dosyaAdi}` — `tur`: `resmi-faturalar`, `ekstreler`, `zip`, `import-xml`, `import-excel`.
- Her dosyanın meta kaydı `StoredFiles` tablosunda (CompanyId, Path, ContentType, Size, CreatedAt, ExpiresAt).
- Dosyalar **hiçbir zaman statik olarak yayınlanmaz**; sadece yetkili `GET /files/{id}` uç noktasından, kiracı kontrolüyle indirilir.
- Dosya adları temizlenir (path traversal engeli); kullanıcıdan gelen ad diske yazılmaz, `Guid` kullanılır.
- Saklama kuralları (K-021), `StoredFile.ExpiresAt` ile:

  | Tür | Saklama |
  |---|---|
  | `ekstreler`, `zip` (üretilen) | 7 gün (`ExpiresAt` = oluşturma + 7 gün); istenince yeniden üretilir |
  | `import-xml`, `import-excel` (yüklenen) | 30 gün |
  | `resmi-faturalar` (faturaya yüklenen resmi PDF) | **Kalıcı** (`ExpiresAt = null`); fatura silinirse (soft delete) dosya da kalır |

- `CleanupExpiredFilesJob` her gece süresi dolan dosyaları ve meta kayıtlarını siler.
- Yedek: dosya deposu kök klasörü ve veritabanı **günlük** yedeklenir (bkz. §13).
- Resmi PDF yükleme doğrulaması: uzantı `.pdf`, içerik `%PDF-` ile başlar, en fazla 10 MB.
- İleride bulut: aynı arayüzle `S3FileStorage` / `AzureBlobFileStorage`; yerel testte MinIO.

## 9. Arka plan işleri (Hangfire, MSSQL depolama)

| İş | Tetikleyici |
|---|---|
| `ExportStatementsZipJob` | Kullanıcı toplu ekstre istediğinde |
| `SendMailJob` | Kullanıcı mail gönderdiğinde (3 deneme) |
| `CleanupExpiredFilesJob` | Her gece |

- Hangfire paneli sadece `SystemAdmin` için, `/admin/jobs` altında.
- Uzun işlerin durumu `ExportJob` tablosundan `GET /exports/{id}` ile sorgulanır (web ve mobil için ortak; websocket gerekmez).

## 10. Mail

- MailKit ile SMTP (SSL/STARTTLS seçimi).
- SMTP şifresi ASP.NET Core **Data Protection** ile şifrelenir (`ISecretProtector`); anahtarlar veritabanında/kalıcı klasörde saklanır, yoksa yeniden başlatmada şifreler çözülemez.
- Şablon motoru: basit `{{Alan}}` yer tutucuları; değerler HTML-encode edilir (enjeksiyon engeli). Bilinmeyen yer tutucu kaydederken doğrulama hatası verir.
- Gönderim arka planda; sonuç `MailLogs` tablosuna.
- **Sistem mailleri** (şifre sıfırlama) `SystemEmailSender` ile uygulamanın kendi SMTP hesabından gider; ayarlar ortam değişkeninden (K-025). Domain kullanılırsa SPF/DKIM kaydı yapılır.
- Şifre sıfırlama token'ı: rastgele, veritabanında özeti saklanır, **tek kullanımlık**, 30 dk geçerli; kullanılınca security stamp yenilenir (tüm oturumlar düşer). "Bu e-posta kayıtlı mı?" bilgisi sızdırılmaz (her zaman aynı yanıt).
- Fatura mailinin eki faturaya yüklenmiş resmi PDF'tir; yoksa `422 OFFICIAL_PDF_REQUIRED` (K-024).

## 11. API tasarım ilkeleri (mobil uyumluluk)

- REST, JSON, `camelCase`, sürümlü yollar `/api/v1`.
- Tarihler ISO 8601 (`DateOnly` → `yyyy-MM-dd`), tutarlar JSON number (string değil) — istemcide `decimal` hassasiyeti için gösterimde `Intl.NumberFormat` kullanılır.
- Sayfalama: `?page=1&pageSize=20` → `{ items, page, pageSize, totalCount }`. `pageSize` en fazla 100.
- Filtre/sıralama query string ile: `?search=&from=&to=&sort=date:desc`.
- Hatalar: `ProblemDetails` + `errorCode` + doğrulama hatalarında `errors: { alan: [mesaj] }`.
- İdempotent olmayan oluşturma uçlarında isteğe bağlı `Idempotency-Key` başlığı (mobilde tekrar gönderime karşı) — Faz 0'da sorulacak.
- Dosya indirme uçları `Content-Disposition` ile; büyük dosyalar stream edilir.
- OpenAPI dokümanı her derlemede üretilir; frontend tipleri buradan üretilebilir.

## 12. Frontend yapısı

```
web/
  src/
    app/
      store.ts            configureStore + RTK Query middleware
      router.tsx          React Router (createBrowserRouter), lazy route'lar
      theme.ts            MUI teması (Mürekkep renkleri — §12.1, tr-TR locale)
      providers.tsx       Redux, Theme, LocalizationProvider (dayjs tr)
      layouts/            PublicLayout (tanıtım), AuthLayout (giriş), AppLayout (yan menü + üst bar,
                          /panel altı), AdminLayout (/admin altı)
    shared/
      api/
        baseApi.ts        createApi + baseQueryWithReauth (tek kaynak)
      components/         PageHeader, MoneyText, ConfirmDialog, ResponsiveTable,
                          EmptyState, ErrorBoundary
      hooks/              useCurrentUser, useDebounce
      utils/              formatMoney, formatDate, taxNumber (VKN/TCKN doğrulama)
      types/              api.ts (OpenAPI'den üretilebilir)
    features/
      tanitim/  auth/  panel/  company/  cariler/  faturalar/  hareketler/  devir/
      raporlar/  ice-aktarim/  mail/  admin/
        ├─ api.ts          baseApi.injectEndpoints({...}) — feature'ın TEK API kapısı
        ├─ slice.ts        (sadece gerekiyorsa; sunucu verisi slice'a kopyalanmaz)
        ├─ components/
        ├─ pages/
        ├─ hooks/
        ├─ types.ts
        ├─ index.ts        dışa açılan public API
        └─ __tests__/
  e2e/                     Playwright testleri
```

### 12.1 Marka ve tema (K-042)
- Ürün adı **Mürekkep**, slogan "İşinizin hesabı her zaman elinizde".
- Logo dosyası: `docs/assets/murekkep-logo.png` (orijinal, 1536×1024, geniş şeffaf kenarlı). `web/public/murekkep-logo.png` bunun **kenar boşlukları kırpılmış** kopyasıdır (1221×444); aksi halde küçük boyutta logo okunmuyor. Şeffaf arka planlıdır; açık zeminde kullanılır.
- Logodan alınan renkler, MUI temasının temeli:

  | Rol | Renk | Kullanım |
  |---|---|---|
  | `primary.main` | `#021033` (koyu lacivert, logo yazısı) | Üst bar, başlıklar, ana butonlar |
  | `secondary.main` | `#0B47A8` (mavi, logodaki kıvrım ve grafik) | Vurgular, bağlantılar, seçili menü, grafik çubukları |
  | `background.default` | `#F5F7FB` (çok açık gri-mavi) | Sayfa zemini |
  | `text.primary` | `#0E1A33` | Metin |

  Renkler `app/theme.ts`'de tek yerde tanımlanır; kontrast WCAG AA'ya göre kontrol edilir (beyaz metin `#021033` ve `#0B47A8` üzerinde AA'yı geçer).
- Tarayıcı sekmesi başlığı: "Mürekkep — Ön Muhasebe"; giriş ekranında ve yan menünün tepesinde logo.
- **Uygulama ikonu** (K-043): `docs/assets/icons/` — kullanıcının verdiği şişe ikonundan, lacivert (`#021033`) yuvarlatılmış kare zemin üzerinde üretildi. `web/public/`'e kopyalanır ve şöyle bağlanır:

  | Dosya | Kullanım |
  |---|---|
  | `favicon.ico` (16/32/48) | Tarayıcı sekmesi |
  | `murekkep-icon-180.png` | `apple-touch-icon` (iPhone ana ekran) |
  | `murekkep-icon-192.png`, `murekkep-icon-512.png` | `manifest.webmanifest` ikonları (Android/PWA) |
  | `murekkep-icon-1024.png` | Ana kaynak (ileride mobil uygulama mağaza ikonu için) |

  Not: İkon detaylı ve parlak (3B) olduğu için 16 piksellik sekme ikonunda sadece şekil olarak seçilir. İleride sade, düz renkli bir SVG ikon çizilirse favicon için o kullanılır.

### Kurallar
- **Sunucu verisi = RTK Query önbelleği.** Redux slice'ları sadece istemci durumu için (auth token, UI tercihleri).
- `baseQueryWithReauth`: `401` gelirse tek seferlik (mutex ile) `/auth/refresh` → isteği tekrarla. Refresh başarısızsa (oturum süresi doldu, kullanıcı/şirket pasifleştirildi) çıkış + bilgilendirme.
- Formlar: React Hook Form + Zod (Faz 0'da sorulacak); sunucudan gelen `errors` alanlara eşlenir.
- Route'lar (`01-PROJE-TANIMI.md` §3): `/` tanıtım (herkese açık, lazy), `/giris` ve şifre sıfırlama sayfaları (herkese açık), `/panel/*` (`RequireAuth` + şirket kullanıcısı), `/admin/*` (`RequireAdmin`). Giriş sonrası role göre yönlendirme; yetkisiz erişimde `/giris`'e dönüş ve giriş sonrası kaldığı sayfaya geri gelme.
- Tanıtım sayfası (`features/tanitim`) **hiçbir API çağrısı yapmaz**; metinler ve iletişim bilgileri `content.ts`'den gelir. Muhasebe ekranlarının kodunu import etmez (paket boyutu küçük kalır).
- Responsive: MUI breakpoint'leri. `xs`'de yan menü `Drawer` (temporary), liste sayfalarında `ResponsiveTable` kart görünümüne geçer. DataGrid sadece `md` ve üstü.
- Erişilebilirlik: tüm form alanlarında label, klavye ile kullanılabilir diyaloglar.
- Para gösterimi: `1.234,56 ₺`; giriş alanlarında Türkçe ondalık ayırıcı (virgül) desteklenir.

## 13. Yayın ortamı (karar Faz 10'da — K-028, AS-8)

Sunucuya Faz 10'a kadar ihtiyaç yoktur; geliştirme ve testler yerelde Docker ile yürür. **Paylaşımlı (shared) hosting uygun değildir:** .NET süreci sürekli çalışamaz (Hangfire: toplu ZIP, mail kuyruğu, gece temizliği), MSSQL ve Docker yoktur. Yönetici yetkili bir VPS veya yönetilen bulut servisi gerekir.

### Ortamdan bağımsız kalmak için (Faz 0'dan itibaren uyulur)
- Tüm ayarlar ve sırlar ortam değişkeninden (JWT anahtarı, bağlantı cümlesi, SMTP, lisans anahtarları, dosya kök klasörü).
- Dosya yolları `Path.Combine` ile; işletim sistemine özgü yol, kayıt defteri veya Windows API'si yok.
- **Data Protection anahtarları** kalıcı bir yerde (veritabanı veya yapılandırılan klasör); aksi halde yeniden başlatmada SMTP şifreleri çözülemez.
- PDF fontları uygulamayla birlikte gelir (QuestPDF'e gömülü), sistem fontlarına güvenilmez.
- API ve React aynı alan adında (`/api` alt yolu) çalışabilecek şekilde yapılandırılır (cookie ve CORS basit kalır).

### Aday 1 — Linux VPS + Docker (öneri)
- Tek sunucuda Docker Compose: `api` (ASP.NET Core), `web` (nginx: React statik dosyaları + `/api` ters vekil + HTTPS), `mssql` (SQL Server 2025 Express, Linux container).
- Kaynak: başlangıç 2 vCPU / 4 GB RAM (SQL Server Linux'ta en az 2 GB RAM ister), büyüyünce 4 vCPU / 8 GB.
- Yaklaşık maliyet (Aralık 2026, DigitalOcean): 4 GB ≈ 24 $/ay, 8 GB ≈ 48 $/ay; günlük sunucu yedeği +%30. Başka Linux VPS sağlayıcıları da aynı kurulumla kullanılabilir.
- Artı: düşük ve sabit maliyet, geliştirme ortamıyla aynı container'lar, sağlayıcı değiştirmek kolay. Eksi: işletim sistemi güncellemesi, güvenlik duvarı ve yedek yönetimi bizde.
- Veritabanı ve dosya deposu Docker volume'larında; yedek betiği cron ile.

### Aday 2 — Windows sunucu + IIS
- IIS + ASP.NET Core Hosting Bundle (.NET 10), in-process; React için URL Rewrite (SPA geri dönüşü).
- **Hangfire için uygulama havuzu her zaman çalışmalı:** `startMode=AlwaysRunning`, `idleTimeout=0`, `preloadEnabled=true`; aksi halde IIS boşta kalan uygulamayı kapatır; mail kuyruğu ve gece temizliği aksar.
- Kaynak: en az 8 GB RAM (Windows + SQL Server). Windows lisansı nedeniyle VPS fiyatı Linux'un genelde birkaç katı.
- Artı: ASP.NET/IIS tecrübesine tanıdık. Eksi: maliyet, container yok (geliştirme ortamından farklı).

### Aday 3 — Azure App Service + Azure SQL
- Yönetilen servisler: yedek, yama ve ölçekleme Azure'da. Artı: işletim yükü yok. Eksi: maliyet daha yüksek ve değişken; Hangfire için App Service "Always On" açık olmalı.

### Her adayda ortak
- **SQL Server Express 2025** ücretsizdir ve üretimde kullanılabilir (veritabanı başına 50 GB, ~1,4 GB tampon bellek, 1 soket/4 çekirdek) ama **SQL Server Agent içermez**; yedekler betikle (Linux'ta cron, Windows'ta Görev Zamanlayıcı) alınır. Azure'da yedek servis tarafından alınır.
- HTTPS (Let's Encrypt), HTTP → HTTPS yönlendirme, HSTS.
- Dosya deposu kök klasörü uygulama klasörünün dışında; günlük yedek ve sunucu dışına kopya (K-021).
