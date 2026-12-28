# CLAUDE.md — Mürekkep (ön muhasebe uygulaması; koddaki ad: Murekkep, K-048)

> Ürün adı **Mürekkep**, slogan **"İşinizin hesabı her zaman elinizde"**. Logo: `docs/assets/murekkep-logo.png`. Marka renkleri ve kullanım: `02-MIMARI.md` §12.1.

Bu dosya Claude Code'un her oturumda okuduğu çalışma kurallarıdır. Ayrıntılar `docs/` altındadır:

| Dosya | İçerik |
|---|---|
| `docs/01-PROJE-TANIMI.md` | Gereksinimler, iş kuralları, roller, cari hareket türleri |
| `docs/02-MIMARI.md` | Backend/frontend mimarisi, klasör yapısı, token, çok kiracılık, para, dosya |
| `docs/03-FAZLAR.md` | Fazlar, her fazın işleri, testleri, kabul kriterleri ve **başlamadan sorulacaklar** |
| `docs/04-KARARLAR.md` | Verilmiş kararlar (karar kaydı) ve açık sorular |

## Proje özeti

Çok şirketli (multi-tenant) bir ön muhasebe uygulaması. Akış: herkese açık tanıtım sayfası (`/`) → giriş (`/giris`) → muhasebe ana ekranı (`/panel`, özet kartlarıyla); SystemAdmin için `/admin`. İçerik: admin panelinden açılan şirketler ve kullanıcılar (üyelik/plan sistemi yok), cari kartlar, alış/satış faturaları, tahsilat/ödeme/çek/senet/dekont hareketleri, yıl sonu devir, cari ekstre PDF (tekli ve toplu ZIP), raporlar, birim fiyat arama, e-Arşiv XML ve Excel ile hızlı ekleme, faturaya resmi PDF yükleme, şirketin kendi SMTP'si ile mail gönderimi. Tüm tutarlar TL, kur dönüşümü yok. API ileride mobil uygulama tarafından da kullanılacak.

## Teknoloji

- **Backend:** C# / .NET 10, ASP.NET Core Web API (controller tabanlı), Clean Architecture, MediatR, FluentValidation, AutoMapper, JWT, EF Core + MSSQL, Hangfire, QuestPDF, MailKit, ClosedXML, Serilog
- **Frontend:** React + **TypeScript** (Vite), React Router, Redux Toolkit + **RTK Query**, **MUI** (+ MUI X DataGrid/Date Pickers, MIT sürümleri), feature bazlı klasör yapısı
- **Yayın:** Ortam Faz 10'de seçilecek (K-028). Kod her iki adaya da uygun yazılır: ayarlar ve sırlar ortam değişkeninden, dosya yolları yapılandırmadan, işletim sistemine özgü kod yok
- **Test:** xUnit, AwesomeAssertions, NSubstitute, Testcontainers (MSSQL), Respawn, NetArchTest · Vitest, React Testing Library, MSW · Playwright (E2E)

## Çalışma kuralları (ZORUNLU)

1. **Faz sırasıyla ilerle.** Oturum başında `docs/03-FAZLAR.md` içindeki durum tablosundan aktif fazı bul. Bir faz bitmeden sonrakine geçme.
2. **Faza başlamadan sor.** Aktif fazın "Başlamadan sorulacaklar" listesindeki her soruyu kullanıcıya sor. Kullanıcının cevabını `docs/04-KARARLAR.md`'ye yeni bir karar olarak yaz.
3. **Birden fazla makul seçenek çıkarsa tahmin etme, sor.** Soru formatı her zaman şudur:
   - Seçenekler (2–4 adet)
   - Her seçeneğin artıları ve eksileri
   - **Önerilen seçenek ve nedeni** (ilk sırada)
4. **Yetkilendirmeye yeni şey ekleme.** Rol, izin veya oturum kuralı `docs/01-PROJE-TANIMI.md`'de yazmıyorsa önce kullanıcıya sor. Mevcut roller: `CompanyUser` (şirket içinde herkes eşit), `SystemAdmin`. Üyelik planı yoktur; plan/özellik kısıtı ekleme.
5. **Metinde olmayan özellik ekleme.** Gerekli görürsen öner ve onay iste (ör. ürün kataloğu, denetim günlüğü, dönem kilidi).
6. **Her faz testlerle biter.** Fazın "Testler" bölümündeki testler yazılmadan ve hepsi geçmeden faz tamamlanmış sayılmaz. Hata düzeltirken önce hatayı yakalayan testi yaz.
7. **Faz kapanışı:** test özetini kullanıcıya göster → `docs/03-FAZLAR.md`'de durumu güncelle → kullanıcı onayı al → sonra sonraki faza geç.
8. Commit'ler küçük ve anlamlı olsun; commit/push sadece kullanıcı isteyince.

## Kod kuralları

### Backend
- Yapı: `src/core/` (Core.Domain, Core.Application, Core.CrossCuttingConcerns, Core.Mailing, Core.Security, Core.Persistence) + `src/Murekkep/` (Domain, Application, Persistence, Infrastructure, WebAPI). Ayrıntı ve bağımlılık tablosu: `02-MIMARI.md` §2.
- **Hiçbir `Core.*` projesi `Murekkep.*` projesine referans vermez.** Core'a sadece başka projede değiştirilmeden çalışacak kod girer; çok kiracılık, roller, devir gibi iş kuralları Murekkep katmanlarında kalır. Core.Security'de izin matrisi (`OperationClaim`) yoktur.
- Veri erişimi: generic repository (`IAsyncRepository` → projeye özel `I<Entity>Repository` → `EfRepositoryBase`). Raporlar ve ekstre için Application'da tanımlı okuma servisleri (`I...ReadService`) kullanılır. Birden fazla kaydı değiştiren işlemler `ITransactionalRequest` ile işaretlenir.
- İş kuralı kontrolleri `Features/<Özellik>/Rules/<Özellik>BusinessRules` sınıfında toplanır.
- Her use case bir MediatR `Command`/`Query` + `Handler` + (varsa) `Validator`. Klasör: `Murekkep.Application/Features/<Özellik>/<Commands|Queries>/<İşAdı>/`.
- Doğrulama FluentValidation ile; `ValidationBehavior` pipeline'ı otomatik çalıştırır. Controller'da doğrulama yazma.
- Controller'lar incedir: sadece `mediator.Send(...)` çağırır.
- **CompanyId asla istekten alınmaz**; token'daki `cid` claim'inden gelir. Kiracı verisi EF global query filter ile süzülür.
- Para alanlarında `decimal` kullan, `double/float` yasak. Yuvarlama: `MidpointRounding.AwayFromZero`, satır bazında 2 hane.
- Hatalar `Core.CrossCuttingConcerns` içindeki exception tipleriyle fırlatılır; `ExceptionMiddleware` bunları RFC 7807 `ProblemDetails` + makine okunur `errorCode`'a çevirir (ör. `OFFICIAL_PDF_REQUIRED`, `CARI_TAX_NUMBER_EXISTS`).
- API yolları `/api/v1/...`; liste uçları sayfalı (`page`, `pageSize`, `totalCount`).
- Tarih/saat: veritabanında UTC; iş tarihi (fatura tarihi vb.) `DateOnly`; saat dilimi `Europe/Istanbul`.

### Frontend
- **Component içinde doğrudan `fetch`/`axios` yasak.** Tüm API çağrıları ilgili feature'ın `api.ts` dosyasındaki RTK Query endpoint'leri üzerinden yapılır.
- Her feature kendi klasöründe: `features/<ad>/{api.ts, components/, pages/, hooks/, types.ts, index.ts, __tests__/}`. Feature'lar birbirine sadece `index.ts` üzerinden erişir.
- Access token sadece bellekte (Redux) tutulur; `localStorage`'a token yazılmaz.
- Para ve tarih biçimi `shared/utils` içindeki `formatMoney` (tr-TR, TRY) ve `formatDate` ile yapılır.
- Görünüm resmi ve sade: MUI teması `app/theme.ts`'de tek yerden yönetilir. Her sayfa mobil (xs), tablet (md) ve masaüstünde (lg) kontrol edilir; küçük ekranda tablolar kart listesine döner.
- Arayüz dili Türkçe.

## Komutlar

```bash
# İlk kurulum
cp .env.example .env                          # şifreleri doldur; .env git'e girmez
dotnet tool restore                           # dotnet-ef (yerel araç)

# Veritabanı (geliştirme)
docker compose up -d mssql mailpit             # mailpit: sistem mailleri, http://localhost:8025
dotnet ef database update -p src/Murekkep/Murekkep.Persistence -s src/Murekkep/Murekkep.WebAPI

# Backend (SDK global.json ile sabit; test koşucusu Microsoft.Testing.Platform)
dotnet build Murekkep.slnx
dotnet test --solution Murekkep.slnx          # tüm testler (Testcontainers için Docker açık olmalı)
dotnet ef migrations add <Ad> -p src/Murekkep/Murekkep.Persistence -s src/Murekkep/Murekkep.WebAPI
dotnet run --project src/Murekkep/Murekkep.WebAPI   # http://localhost:5080 — ConnectionStrings__Default ortam değişkeni gerekli

# Frontend (web/ klasöründe) — geliştirmede /api istekleri localhost:5080'e yönlenir
npm run dev                                   # http://localhost:5173
npm run test
npm run lint
npm run typecheck
npm run test:e2e                              # Playwright: üretim derlemesi + gerçek API (5081) + Murekkep_E2E veritabanı; mssql açık olmalı
npm run api:types                             # API çalışırken OpenAPI'den src/shared/types/api.ts üretir

# Demo verisi (kök dizinde, API çalışırken; yerel veritabanına bir demo firma, kullanıcı, 15 cari ve hareketlerini ekler)
node --env-file=.env tests/demo/demo-veri.mjs

# Yük ve güvenlik (Git Bash, kök dizinde; Docker + mssql açık olmalı; ikisi de Murekkep_Load veritabanını siler ve yeniden kurar)
tests/load/run.sh                             # k6: 20 kullanıcı, 40 sn (SKIP_SEED=1: var olan veriyle)
tests/security/zap.sh                         # OWASP ZAP: web + API; raporlar artifacts/zap/
```

## Lisans notları
- MediatR (v13+) ve AutoMapper (v15+) ticari lisanslıdır; yıllık geliri 5 milyon USD altındaki şirketler için ücretsiz Community lisansı vardır ama **lisans anahtarı** gerekir. Anahtar `appsettings`'e değil ortam değişkenine konur.
- QuestPDF: yıllık geliri 1 milyon USD altı için ücretsiz Community lisansı.
- FluentAssertions 8+ ticari olduğu için **AwesomeAssertions** kullanılır.
