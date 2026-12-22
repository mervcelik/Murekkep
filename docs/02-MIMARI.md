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
| Refresh token | 64 bayt rastgele değer; veritabanında **SHA-256 özeti** saklanır. Ömür: "Beni hatırla" işaretliyse (ve mobilde her zaman) 14 gün kayan; işaretsizse girişten itibaren en fazla 12 saat, sabit (K-063). Her kullanımda **rotasyon** (eskisi iptal, yenisi verilir; kalıcılık ve sabit bitiş yeni token'a geçer) |
| Tekrar kullanım tespiti | İptal edilmiş bir refresh token tekrar gelirse aynı "token ailesinin" tamamı iptal edilir (çalınma şüphesi) |
| Web'de saklama | Access token sadece Redux belleğinde. Refresh token **httpOnly + Secure + SameSite=Strict** cookie, `Path=/api/v1/auth`. "Beni hatırla" işaretsizse cookie'nin `Expires`'ı yoktur (oturum çerezi, tarayıcı kapanınca silinir) |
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

### Güvenlik başlıkları ve CORS (Faz 10)
- **API** (`SecurityHeadersMiddleware`, her yanıtta, hata yanıtları dahil): `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, CSP `default-src 'none'`, `Referrer-Policy: no-referrer`, `Cross-Origin-Resource-Policy: same-site`, varsayılan `Cache-Control: no-store`. `Server` başlığı kapalı. HSTS (365 gün) Development dışında ve HTTPS'te.
- **Web** (`web/security-headers.ts`): CSP'de `script-src 'self'`; `style-src` MUI/Emotion için `'unsafe-inline'` içerir; `blob:` PDF ve logo önizlemesi içindir. `vite preview` bu başlıkları gönderir, yani E2E testleri CSP altında koşar. **Yayında web sunucusu aynı başlıkları göndermelidir** (nginx/IIS ayarı bu dosyadan yazılır).
- **CORS:** sadece `Cors:AllowedOrigins`; yöntemler GET/POST/PUT/DELETE, başlıklar `Authorization`, `Content-Type`, `X-Client-Type`, `X-Requested-With`.
- **IDOR:** `IdorTests`, kimlik alan bütün şirket uçlarını rota tablosuyla karşılaştırır; yeni bir `{id}` ucu listeye eklenmezse test kalır.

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
- Fatura kaydedilince faturaya bağlı **tek** hareket oluşturulur (`SourceType=Invoice`); bu hareket sadece fatura üzerinden değişir (`/transactions` uçlarında `409 TRANSACTION_MANAGED_BY_INVOICE`).
- Tahsilat, ödeme, çek, senet ve borç/alacak dekontu elle girilir (`SourceType=Manual`, `SourceId=Id`); yön türden gelir (`Domain/Transactions/TransactionRules`). Tahsilat/ödemede `PaymentMethod` (Nakit / Havale-EFT / Kredi kartı; K-064, kasa/banka hesabı yok).
- Çek/senet detayı (no, banka, şube, keşideci/borçlu) `CariTransactionInstruments` tablosunda, hareketle 1-1 (EF owned type); vade hareketin `DueDate` alanıdır. Çekte no + banka + vade, senette no + vade zorunludur.
- Uçlar: `POST/GET/PUT/DELETE /api/v1/transactions[/{id}]`; `GET /cariler/{id}/transactions` (yürüyen bakiye; sıra tarih, sonra oluşturulma; `descending=true` sadece gösterimi çevirir); `GET /cariler/{id}/balance?asOf=` (o gün dahil).
- Bakiye hesaplaması her zaman hareketlerden yapılır (cari kartında bakiye kolonu tutulmaz; gerekirse ileride okuma modeli eklenir).
- İndeks: `(CompanyId, CariId, Date)`.
- Fatura/hareket silme: **soft delete** (K-059); silinen kayıt bakiyeye girmez.

## 7. Devir tasarımı

- `CarryOver`: CompanyId, CariId, Year (devrin açılış yılı, ör. 2027), Amount/AmountTry, DebitCredit, Source (`Calculated` | `Manual`), IsStale, CalculatedAt, TransactionId. Cari + yıl başına tek kayıt (filtreli tekil indeks).
- `CarryOverRun`: şirketin bir yıl için devri çalıştırdığını tutar (Year, RunAt, IsStale). "Devir yapıldı mı" ve hatırlatma (K-037) buradan okunur.
- **Hesaplanan devir(Y)** = Y-01-01'den önceki tüm hareketlerin (elle devir hareketleri dahil) işaretli toplamı. Önceki devire dayanmaz; zincirde her yıl bağımsız ve doğru hesaplanır. Sıfır bakiyeye kayıt yazılmaz (K-066). Hesaplanan devir **hareket yazmaz**: bakiye zaten önceki hareketlerin toplamıdır, çift sayım olmaz.
- **Elle devir** (önceki yıl verisi olmayan cari): `CariTransaction` olarak da yazılır (Type/SourceType = `CarryOver`, SourceId = devir Id, tarih Y-01-01, "Devir (açılış)"). Böylece bakiye ve ekstre onu içerir. Cari Y'den önce hareketi ya da daha eski devri varsa `409 CARRY_OVER_HAS_PRIOR_DATA`. Bu hareket hareket uçlarından değiştirilemez: `409 TRANSACTION_MANAGED_BY_CARRY_OVER`.
- Ekstre(Y) = Devir(Y) + Y yılı hareketleri.
- **Güncel değil işareti** (K-065): `CarryOverStaleInterceptor` (SaveChanges, Tenant ile Audit arasında). Bakiyeyi etkileyen bir hareket değişikliği (ekle/sil, Date, CariId, AmountTry, DebitCredit) eski ve yeni tarihine göre daha sonraki yılların `Calculated` devirlerini ve `CarryOverRun`'larını `IsStale = true` yapar. Fatura düzenleme de hareketleri değiştirdiği için aynı yoldan işaretlenir.
- **Devir yap / Yeniden hesapla** (`POST /carry-overs/{year}/run`): Y ve devri yapılmış sonraki yıllar sırayla, her yıl ayrı kaydedilerek hesaplanır (zincir). İdempotent.
- `Manual` devir, hesaplanan değer sıfır değilse onaysız ezilmez. Çakışma olarak döner ve "güncel değil" kalır. `overwriteManual: true` ile hesaplanana çevrilir, elle devir hareketi silinir.
- Eşzamanlılık: aynı şirket için tek devir işlemi. `sp_getapplock` (transaction kapsamlı, `Murekkep.CarryOver.{companyId}`); zaman aşımında `409 CARRY_OVER_IN_PROGRESS`.
- Uçlar: `GET /carry-overs/status?year=`, `GET /carry-overs?year=&search=&page=&pageSize=`, `POST /carry-overs/{year}/run`, `PUT /carry-overs/manual`, `DELETE /carry-overs/{id}` (sadece elle devir; değilse `409 CARRY_OVER_NOT_MANUAL`).
- Devir **sadece kullanıcı tetikleyince** çalışır (K-036); zamanlanmış devir işi yoktur. İşlem senkron çalışır (tek transaction); çok büyük şirketlerde süre uzarsa Hangfire'a taşınabilir. Geçerli yıl aralığı 2000 – (bu yıl + 1).
- Ön yüz: `/panel/devir` (yıl seçimi, durum, liste, elle devir, çakışma onayı). Ana ekranda hatırlatma ve "güncel değil" bandı (`CarryOverReminder`).

## 7.1 Cari ekstre

- Veri modeli `StatementBuilder` (Application, saf; PDF'ten bağımsız test edilir). Devir satırı = Y-01-01 öncesi tüm hareketlerin bakiyesi + yıl içindeki elle devir hareketleri. Devir güncel olduğunda bu değer hesaplanan devirle (§7) aynıdır. Devir yapılmamış veya güncel değilse de ekstre doğru kalır.
- Satırlar: tarih, belge no (fatura no, yoksa çek/senet no), tür, açıklama (sadece elle girilen harekette), vade, borç, alacak, yürüyen bakiye. Toplamlar devir satırını içerir; kapanış = toplam borç − toplam alacak.
- Uçlar: `GET /cariler/{id}/statement?year=` (JSON), `&format=pdf` (PDF). Toplu: §9.
- Okuma: `IStatementReadService` (Persistence). Toplu ZIP kapsamı (K-069): yıl içinde hareketi olan **veya** yıl başı bakiyesi sıfır olmayan cariler, ünvan sırasıyla.
- PDF: QuestPDF (Community lisansı), A4 dikey. Font paketle gelen Lato'dur (sistem fontu kapalı; Türkçe karakterler her sunucuda aynı çıkar). Tutarlar `1.234,56`, bakiye `(B)`/`(A)`, para birimi TL. Başlıkta logo (varsa) + şirket bilgileri + cari kutusu; tablo başlığı her sayfada tekrar eder; altbilgide sayfa numarası. Bozuk logo ekstreyi engellemez, logosuz üretilir.

## 7.2 Raporlar ve ana ekran (Faz 7)

- Okuma: `IReportReadService` ve `IDashboardReadService` (Application'da arayüz, Persistence'ta `AsNoTracking` + projeksiyon). Kiracı ve silinmiş kayıt filtreleri her sorguda geçerli.
- İade faturası tutarları raporlarda **eksi** yazılır ve toplamlardan düşülür. "KDV dahil" = fatura genel toplamı (`GrandTotal`); tevkifat ayrı sütundur, "cari tutarı" = genel toplam − tevkifat.
- Uçlar (`/api/v1`, hepsi `CompanyUser`):

| Uç | Rapor | Sayfalı |
|---|---|---|
| `GET /reports/cari-balances?asOf=&side=All\|Debit\|Credit&includeZero=&search=` | Cari bakiye listesi; `asOf` boşsa tüm hareketler (cari kartındaki bakiye) | evet |
| `GET /reports/invoices?direction=&from=&to=&cariId=&kind=` | Fatura listesi (yön zorunlu) | evet |
| `GET /reports/monthly?year=` | Aylık alış/satış özeti (12 ay) | hayır |
| `GET /reports/vat?from=&to=` | KDV özeti: yön + oran; tevkifat yön toplamında | hayır |
| `GET /reports/due?from=&to=&side=&kind=Invoice\|Cheque\|Note&cariId=` | Vade raporu; `daysLeft` bugüne göre (eksi = geçmiş) | evet |
| `GET /reports/unit-prices?q=&direction=&from=&to=&cariId=` | Birim fiyat arama (K-072) | evet |
| `GET /cariler/{id}/statement?year=&format=xlsx` | Cari ekstre Excel | — |
| `GET /dashboard/summary` | Ana ekran özeti, tek istek | — |

- Sayfalı rapor yanıtı `GetListResponse` alanları + `summary`; özet her zaman filtrelenmiş kümenin **tamamından** hesaplanır.
- **Excel (K-071):** her rapor ucu `format=xlsx` ile `.xlsx` döner (ClosedXML, `IExcelReportWriter`, Infrastructure). Sayılar gerçek sayı hücresidir, başlıkta filtre bilgisi, başlık satırında otomatik filtre ve dondurulmuş bölme vardır. Excel'de sayfalama yoktur; 50.000 satırı aşan istek `400 REPORT_TOO_LARGE`.
- **Birim fiyat arama:** `InvoiceLine.SearchText` (Türkçe kurallarla küçük harf, boşluk tekleştirilmiş) üzerinde `LIKE '%…%'`; arama metni de aynı normalize edilir. En az 2 karakter. İstatistikler (en düşük/yüksek, basit ortalama, son fiyat, toplam miktar) iade kalemleri hariç; birim fiyatlar iskonto öncesi. `SearchText` ikili karşılaştırma (`Latin1_General_100_BIN2`) kullanır; metin zaten normalize yazıldığı için sonuç aynıdır, tarama daha ucuzdur (Faz 10).
- **Ana ekran:** toplam alacak/borç tüm hareketlerden (cari kartlarıyla aynı); bu ay = Europe/Istanbul takvim ayı; yaklaşan vadeler bugün…bugün+7 (bugün dahil), geçmiş vadeler bugün−30…bugün−1 (K-073), her listede ilk 10 kayıt + toplam adet; son 5 fatura fatura tarihi, sonra giriş sırasıyla; devir durumu `GetCarryOverStatusQuery` ile aynı.
- Frontend `features/raporlar`: filtreler adres çubuğunda Türkçe parametrelerle tutulur (`yon`, `bas`, `bit`, `cari`, `tur`, `bakiye`, `kapsam`, `belge`, `ara`, `yil`, `sayfa`); ana ekran kartları filtreli rapora bağlanır. Tablolar mevcut sayfalarla aynı şekilde MUI `Table` (md+) / kart listesi (xs) ile yapıldı; DataGrid kullanılmadı. Birim fiyat arama menüde ayrı (`/panel/birim-fiyat`).

### Yük ölçümü (Faz 10)

`tests/load/run.sh`: k6 ile 20 eşzamanlı kullanıcı, 40 sn, ayrı `Murekkep_Load` veritabanı. Veri: 2 şirket; her birinde ~500 cari, 20.000 fatura, 60.000 kalem, 30.000 hareket. Geliştirme bilgisayarında, API + SQL Server + k6 aynı makinede ölçüldü; yayın sunucusunda yeniden ölçülmeli.

| İstek | p95 önce | p95 sonra |
|---|---|---|
| Fatura listesi | 76 ms | 74 ms |
| Cari ekstre (ekran) | 32 ms | 31 ms |
| Cari ekstre (PDF) | 217 ms | 58 ms |
| Ana ekran özeti | 552 ms | 264 ms |
| Birim fiyat arama | 1.340 ms | 651 ms |
| Vade raporu | 137 ms | 179 ms |

"Sonra": `SearchText` ikili karşılaştırma + `CariTransactions (CompanyId, DueDate)` indeksi (`SearchAndDueIndexes`). Tek koşular karşılaştırıldı; küçük farklar ölçüm gürültüsüdür. Hata oranı %0. Betik sonunda en çok CPU harcayan sorguları (Query Store) da yazar.

## 7.3 Hızlı ekleme: XML ve Excel (Faz 8)

- Uçlar (`/api/v1`, hepsi `CompanyUser`, `ImportsController`):

| Uç | Ne yapar |
|---|---|
| `POST /imports/invoice-xml/preview` (multipart `file`) | UBL-TR XML'i okur, **kaydetmeden** fatura taslağı + XML/hesaplanan toplamlar + notlar + uyarılar döner |
| `GET /imports/cari-excel/template` | `Cari-Aktarim-Sablonu.xlsx` (başlıklar, zorunlu alanlarda `*`, metin biçimli hücreler, "Açıklama" sayfası) |
| `POST /imports/cari-excel/preview` (multipart `file`) | Satırları ve satır bazlı hataları döner; kaydetmez |
| `POST /imports/cari-excel/commit` `{ rows }` | Sunucuda tekrar doğrular; tek transaction, hepsi ya da hiçbiri (K-076). Hata → `400`, anahtarlar `rows[i].alan` |

- **XML kaydı** ayrı uç değildir: taslak normal fatura formuna dolar, kayıt `POST /invoices` ile yapılır (`source: "Xml"`). İstekte `newCari` varsa (`cariId` boş) cari aynı transaction'da açılır (K-075); vergi numarası çakışırsa `409 CARI_TAX_NUMBER_EXISTS`.
- **Güvenlik:** `DtdProcessing.Prohibit`, `XmlResolver = null`, `MaxCharactersFromEntities = 0`; DTD içeren dosya `422 INVOICE_XML_UNSAFE`. Dosya en fazla 5 MB (`413 INVOICE_XML_TOO_LARGE` / `CARI_EXCEL_TOO_LARGE`), sadece `.xml` / `.xlsx`. Excel en fazla 2.000 satır (`CARI_EXCEL_TOO_MANY_ROWS`, K-077).
- **Yön:** `IADE`/`TEVKIFATIADE` → tür İade; yön = (biz satıcıyız) == (normal fatura) ? Satış : Alış. Cari karşı taraftır. Şirket vergi no hiçbir tarafta yoksa `422 INVOICE_XML_NOT_OURS`; para birimi TRY değilse `422 INVOICE_XML_CURRENCY`; okunamayan XML `422 INVOICE_XML_INVALID` (satır numarasıyla).
- **Eşleme:** KDV `TaxTypeCode 0015`; tevkifat yüzdesi onda bire çevrilir (50 → 5/10); iskonto oranı XML tutarını birebir veriyorsa oran, vermiyorsa tutar olarak alınır; bilinmeyen birim kodu "Diğer" + birim adı = kod. Uyarı kodları: `CARI_NOT_FOUND`, `CARI_INACTIVE`, `ETTN_EXISTS`, `INVOICE_NO_EXISTS`, `TOTAL_MISMATCH` (fark > 0,01 ₺), `UNSUPPORTED_VAT_RATE`, `UNSUPPORTED_WITHHOLDING`, `UNKNOWN_UNIT`, `ROUNDED`.
- **Excel okuma** (`ICariExcelFile`, ClosedXML, Infrastructure): başlık satırı ilk 10 satırda zorunlu sütunlarla bulunur; başlıklar Türkçe karakterden arındırılıp eş anlamlılarla eşlenir (sütun sırası serbest); boş satırlar atlanır; sayı olarak girilmiş 9 haneli vergi no başına 0 alır. Doğrulama `CariImportValidator`: cari kuralları + dosya içi tekrar + veritabanında kayıtlı vergi no (`EXISTS`).
- **Saklama:** yüklenen dosyalar `StoredFile` olarak `ImportXml` / `ImportExcel` türüyle 30 gün tutulur (K-021).
- Frontend `features/aktarim`: `/panel/faturalar/xml` (bırakma alanı → özet + uyarılar → `InvoiceForm` dolu) ve `/panel/cariler/excel` (md+ MUI X DataGrid hücre düzenleme, xs kart listesi + düzenleme diyaloğu). İstemci aynı kuralları zod ile anında uygular; "zaten kayıtlı" hatası sunucudan gelir ve değer değişince kalkar.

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
- **Şirket logosu** (K-068): `PUT/GET/DELETE /company/logo`, PNG veya JPG (içerik imzasıyla), en fazla 1 MB. `StoredFileKind.CompanyLogo`, kalıcı, yol `{companyId}/sirket/logo-{guid}.{png|jpg}`. `Company.LogoFileId` ile bağlı; değiştirilen veya kaldırılan logo diskten silinir.
- **Dosya adları** (`Domain/Files/FileNames`): yüklenen ad sadece gösterim için temizlenir (yol parçaları, `..`, yasak karakterler atılır; Türkçe korunur). Üretilen dosyalarda ad ASCII'ye çevrilir: `Ekstre-2026-Cag-Gida-Ltd.pdf`, `Ekstreler-2026-{sirket}.zip`.
- **İndirme:** `GET /files/{id}` kiracı filtresiyle çalışır; başka şirketin dosyası ya da süresi dolmuş dosya `404` döner. Tekli ekstre PDF'i istek anında üretilir ve depoya yazılmaz (her istekte güncel). Toplu ZIP `zip` türünde 7 gün saklanır.
- İleride bulut: aynı arayüzle `S3FileStorage` / `AzureBlobFileStorage`; yerel testte MinIO.

## 9. Arka plan işleri (Hangfire, MSSQL depolama)

| İş | Tetikleyici |
|---|---|
| `ExportStatementsZipJob` | Kullanıcı toplu ekstre istediğinde |
| `SendMailJob` | Kullanıcı fatura/ekstre maili gönderdiğinde (3 deneme: hemen, 1 dk, 5 dk) |
| `CleanupExpiredFilesJob` | Her gece |

- Kurulum `InfrastructureServiceRegistration`'da: MSSQL depolama (şema `HangFire`, ilk açılışta kurulur), 2–4 worker. `BackgroundJobs:Mode=Inline` (entegrasyon testleri) Hangfire kurmaz; iş aynı süreçte, ayrı DI kapsamında hemen çalışır. E2E gerçek Hangfire ile çalışır.
- İşler kullanıcısız çalışır: kiracı iş parametresinden `JobTenantContext`'e verilir, `ICurrentUser.CompanyId` onu döner (kiracı filtresi ve `TenantInterceptor` aynen işler).
- `ExportStatementsZipJob` (kodda `StatementsZipJob` → `BuildStatementsZipCommand`): `ExportJobs` tablosunda `Queued → Running → Completed | Failed`, ilerleme `Processed/Total`. Aynı yıl için bekleyen/çalışan iş varsa yenisi açılmaz. Hata ayrıntısı loga yazılır, kullanıcıya genel mesaj döner; otomatik yeniden deneme yoktur, kullanıcı "Tekrar dene" der.
- `CleanupExpiredFilesJob`: `BackgroundJobs:CleanupCron` (varsayılan `0 3 * * *`, Europe/Istanbul), 2 yeniden deneme.
- Hangfire paneli sadece `SystemAdmin` için, `/admin/jobs` altında. **Faz 10'a bırakıldı**: panel cookie ile kimlik ister, access token bellekte olduğu için ayrı bir yetkilendirme gerekir.
- Uzun işlerin durumu `ExportJob` tablosundan `GET /exports/{id}` ile sorgulanır (web ve mobil için ortak; websocket gerekmez). Başlatma: `POST /exports/statements-zip {year}` → `202`. Web istemcisi 1,5 sn'de bir sorar; iş bitince sorgu durur.

## 10. Mail

**Şirket maili (Faz 9)**: fatura ve ekstreler şirketin kendi SMTP hesabından gönderilir (01-PROJE-TANIMI.md §11).

- **Ayarlar** (`MailSettings`, şirket başına bir satır): Host, Port, Security (`None | SslOnConnect | StartTls`), Username, şifreli Password, FromName (boşsa şirket ünvanı), FromAddress, `BccSelfByDefault` (K-080). Şifre API yanıtında hiç dönmez (`hasPassword` döner); kaydederken boş bırakılırsa eskisi korunur, kullanıcı adı silinirse şifre de silinir.
- **Şifreleme**: ASP.NET Core Data Protection (`ISecretProtector`, amaç `Murekkep.MailSettings.Password.v1`, uygulama adı `Murekkep`). Anahtar halkası `DataProtection:KeysPath` klasöründe (varsayılan `{FileStorage:RootPath}/_keys`) tutulur. **Bu klasör yedeklenmelidir**; kaybolursa kayıtlı SMTP şifreleri çözülemez, kullanıcı şifreyi yeniden girer (`422 MAIL_PASSWORD_UNREADABLE`).
- **SMTP hedef kısıtı (SSRF)**: `CompanyMail` ayarları. Port sadece `AllowedPorts` (25, 465, 587, 2525); sunucu adı çözülür ve özel/yerel ağ adresleri (127/8, 10/8, 172.16/12, 192.168/16, 169.254/16, IPv6 karşılıkları) reddedilir. Geliştirmede ve testte `AllowAnyPort`/`AllowPrivateNetwork` açıktır (Mailpit 1025). Not: kontrol ile bağlantı arasında DNS yeniden bağlama (rebinding) riski kalır; Faz 10'da çıkış güvenlik duvarıyla kapatılır.
- **Şablonlar** (`MailTemplate`, şirket başına tür başına bir satır: `Invoice`, `Statement`, `Signature`): kayıt yoksa koddaki varsayılan metin kullanılır; "Varsayılana dön" satırı siler. Düzenleyici TipTap (K-078); gövde sunucuda `HtmlSanitizer` ile temizlenir (p, br, strong, em, u, s, a, listeler, blockquote, h2/h3, img, span, div; http/https/mailto; stil yok).
- **Yer tutucular** `{{Alan}}` (büyük/küçük harf ve boşluk duyarsız):

  | Şablon | Yer tutucular |
  |---|---|
  | Fatura | CariUnvan, FaturaNo, FaturaTarihi, VadeTarihi, GenelToplam, SirketUnvan, SirketLogo |
  | Ekstre | CariUnvan, Yil, Bakiye, SirketUnvan, SirketLogo |
  | İmza | SirketUnvan, SirketLogo |
  | Konu | gövdedekiler, SirketLogo hariç (düz metin) |

  Değerler HTML-encode edilir (yalnızca `< > & " '`; Türkçe harfler olduğu gibi). Bilinmeyen yer tutucu şablon kaydında ve gönderimde `400` doğrulama hatasıdır. `{{SirketLogo}}` gönderimde `<img src="cid:sirket-logo">` olur ve logo maile gömülü (inline) eklenir; logo yoksa boş kalır.
- **Gönderim akışı**: `GET .../mail-draft` taslak döner (alıcı carinin e-postası, şablon + imza doldurulmuş, `{{SirketLogo}}` henüz yer tutucu, ek adı, kalan hak). Kullanıcı düzenler → `POST .../send-mail` → `MailLog (Queued)` + `SendMailJob` → `202`. İş, ekleri gönderim anında üretir/okur (fatura: resmi PDF baytları aynen, K-024; ekstre: o yılın ekstre PDF'i). Geçici hatada (bağlantı, zaman aşımı, 4xx SMTP) `Retrying`, en fazla 3 deneme; kalıcı hatada (kimlik doğrulama, reddedilen alıcı) veya 3. denemeden sonra `Failed` ve Türkçe hata mesajı.
- **Test maili** (`POST /mail/settings/test`): formdaki (kaydedilmemiş) ayarlarla eşzamanlı gönderir; hata `422 MAIL_SEND_FAILED` ve `Failed` log.
- **Günlük sınır** (K-079): şirket başına 200 mail (test mailleri dahil), İstanbul gününe göre; aşımda `429 MAIL_DAILY_LIMIT`. Tek gönderimde en fazla 10 alıcı.
- **Uç noktalar**: `GET/PUT /mail/settings`, `POST /mail/settings/test`, `GET /mail/templates`, `PUT/DELETE /mail/templates/{kind}`, `GET /mail/logs?kind&status&invoiceId&cariId&page&pageSize`, `GET /invoices/{id}/mail-draft`, `POST /invoices/{id}/send-mail`, `GET /cariler/{id}/statement/mail-draft?year`, `POST /cariler/{id}/statement/send-mail`.
- **Hata kodları**: `OFFICIAL_PDF_REQUIRED` (422), `MAIL_SETTINGS_REQUIRED` (422), `MAIL_SEND_FAILED` (422), `MAIL_PASSWORD_UNREADABLE` (422), `MAIL_DAILY_LIMIT` (429).
- **Frontend**: `features/mail` — `/panel/mail` (SMTP ayarları, şablonlar ve imza, gönderim geçmişi sekmeleri), `SendMailDialog` (fatura detayı ve cari detayından; düzenleyici ilk açılışta yüklenen ayrı `editor` parçasında).

**Sistem mailleri**
- MailKit ile SMTP (SSL/STARTTLS seçimi), `Core.Mailing`.
- **Sistem mailleri** (şifre sıfırlama) `SystemEmailSender` ile uygulamanın kendi SMTP hesabından gider; ayarlar ortam değişkeninden (K-025). Domain kullanılırsa SPF/DKIM kaydı yapılır.
- Şifre sıfırlama token'ı: rastgele, veritabanında özeti saklanır, **tek kullanımlık**, 30 dk geçerli; kullanılınca security stamp yenilenir (tüm oturumlar düşer). "Bu e-posta kayıtlı mı?" bilgisi sızdırılmaz (her zaman aynı yanıt).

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
