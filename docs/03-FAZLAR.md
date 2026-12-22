# 03 — Fazlar

## Durum tablosu

| Faz | Başlık | Durum |
|---|---|---|
| 0 | Altyapı ve proje iskeleti | ☑ Tamamlandı (2026-12-08) |
| 1 | Tanıtım sayfası, kimlik doğrulama ve admin paneli (şirket/kullanıcı yönetimi) | ☑ Tamamlandı (2026-12-08) |
| 2 | Cari kartlar | ☑ Tamamlandı (2026-12-08) |
| 3 | Faturalar (alış/satış/iade, kalemler, notlar) | ☑ Tamamlandı (2026-12-17) |
| 4 | Diğer cari hareketler ve bakiye | ☑ Tamamlandı (2026-12-17) |
| 5 | Dönem sonu devir | ☑ Tamamlandı (2026-12-17) |
| 6 | PDF, cari ekstre, toplu ZIP, dosya depolama | ☑ Tamamlandı (2026-12-17) |
| 7 | Raporlar, birim fiyat arama ve ana ekran özeti | ☑ Tamamlandı (2026-12-21) |
| 8 | Hızlı ekleme: e-Arşiv XML ve Excel cari aktarımı | ☑ Tamamlandı (2026-12-21) |
| 9 | Mail sistemi | ☑ Tamamlandı (2026-12-22) |
| 10 | Sertleştirme, uçtan uca testler, yayına hazırlık | ◐ Devam ediyor (yayından bağımsız işler; yayın ertelendi, K-083) |

Durum değerleri: ☐ Başlamadı · ◐ Devam ediyor · ☑ Tamamlandı (testler geçti + kullanıcı onayladı)

## Her faz için ortak "Bitti" tanımı

- [ ] "Başlamadan sorulacaklar" cevaplandı ve `04-KARARLAR.md`'ye yazıldı
- [ ] `dotnet build` ve `npm run build` uyarısız/hatasız
- [ ] `dotnet test` ve `npm run test` tamamen yeşil; yeni kodun testleri yazıldı
- [ ] Application katmanında yeni handler/validator'ların satır kapsamı ≥ %80
- [ ] `npm run lint` ve `npm run typecheck` temiz
- [ ] Yeni ekranlar xs / md / lg genişliklerde elle kontrol edildi
- [ ] Kiracı izolasyonu testi: yeni her uç nokta için "başka şirketin verisine erişemez" testi var
- [ ] Bu dosyadaki durum güncellendi, kullanıcıya özet sunuldu ve onay alındı

> **Soru formatı hatırlatma:** Her soruda seçenekleri, artı/eksilerini ve önerilen seçeneği gerekçesiyle sun. Aşağıdaki "(öneri: …)" notları başlangıç noktasıdır; kullanıcıya sorarken genişlet.

---

## Faz 0 — Altyapı ve proje iskeleti

**Amaç:** Her şeyin üzerine kurulacağı, testleri ve CI'ı çalışan boş ama doğru yapılandırılmış çözüm.

**Başlamadan sorulacaklar**
> Verilmiş kararlar: `core/` + `Murekkep/` iki klasörlü yapı (K-029); generic repository + raporlar için okuma servisleri (K-030).

1. Form kütüphanesi: React Hook Form + Zod mu, Formik + Yup mu, MUI ile elle mi? (öneri: RHF + Zod — performanslı, TS ile tip çıkarımı)
2. Frontend API tipleri: OpenAPI'den otomatik üretim (`@rtk-query/codegen-openapi` veya `openapi-typescript`) mi, elle mi? (öneri: `openapi-typescript` ile sadece tipler, endpoint'ler elle — kontrol bizde, tipler senkron)
3. CI: GitHub Actions kurulsun mu? (öneri: evet; build + test her push'ta)
4. `Idempotency-Key` desteği şimdi mi, Faz 10'de mi? (öneri: Faz 10)
5. ~~Koddaki proje/çözüm adı~~ → cevaplandı: `Murekkep` (K-048)

**Backend işleri**
- Çözüm ve projeler (`02-MIMARI.md` §2): `src/core/*` ve `src/Murekkep/*`, solution folder'larıyla; `Directory.Build.props` (nullable, warnings as errors, analyzers)
- `docker-compose.yml`: MSSQL 2025 (geliştirme)
- **Core paketleri (ilk sürüm):**
  - `Core.Domain`: `Entity<TId>`, `IAuditable`, `ISoftDelete`, `ValueObject`
  - `Core.CrossCuttingConcerns`: exception tipleri + `ExceptionMiddleware` (`ProblemDetails` + `errorCode`), Serilog yardımcıları
  - `Core.Application`: Validation, Logging, Performance, Transaction, Caching pipeline'ları; `PageRequest`, `GetListResponse<T>`, `BaseBusinessRules`
  - `Core.Persistence`: `IAsyncRepository`, `EfRepositoryBase` (soft delete dahil), `IPaginate`, `DynamicQuery`
  - `Core.Security` ve `Core.Mailing` iskeletleri (içleri Faz 1 ve Faz 9'da dolar)
- `Murekkep.Persistence`: `AppDbContext`, `AuditInterceptor`, ilk migration; servis kayıt sınıfları (`*ServiceRegistration`)
- MediatR, FluentValidation, AutoMapper kaydı (lisans anahtarı ortam değişkeninden)
- Serilog (konsol + dosya), health check (`/health`), API versiyonlama, OpenAPI
- CORS (geliştirmede `localhost:5173`)

**Frontend işleri**
- Vite + React + TS, ESLint + Prettier, MUI teması Mürekkep renkleriyle (`02-MIMARI.md` §12.1), logo ve ikonlar `web/public/`'e (`favicon.ico`, `apple-touch-icon`, `manifest.webmanifest`), yol takma adları (`@/app`, `@/shared`, `@/features`)
- Redux store, `baseApi` (henüz reauth olmadan), router, MUI tema (resmi palet, `trTR` locale), `AppLayout` (responsive yan menü + üst bar), `AuthLayout`
- `shared/utils`: `formatMoney`, `formatDate`
- ESLint kuralı: `features/**` ve `shared/components/**` içinde `fetch(`/`axios` kullanımı yasak (`no-restricted-globals` / `no-restricted-imports`)

**Testler**
- Mimari testleri (NetArchTest): `02-MIMARI.md` §2.3 tablosundaki her satır; özellikle **hiçbir `Core.*` → `Murekkep.*` referansı yok**, `Murekkep.Domain` EF Core'a bağımlı değil, `Murekkep.Application` → Persistence/Infrastructure/WebAPI bağımlılığı yok, controller'lar Persistence/Infrastructure'a bağımlı değil
- Core birim testleri: `EfRepositoryBase` (SQLite in-memory veya Testcontainers ile) — ekle/güncelle/soft delete/sayfalama; `DynamicQuery` filtre ve sıralama; `TransactionScopeBehavior` hata olunca geri alır
- Entegrasyon: `WebApplicationFactory` + Testcontainers MSSQL + Respawn altyapısı; `/health` 200 döner
- Birim: `ValidationBehavior` geçersiz istekte `ValidationException` fırlatır; hata middleware'i doğru `ProblemDetails` üretir
- Frontend: Vitest + RTL + MSW kurulumu; `formatMoney(1234.5) === "1.234,50 ₺"`; `AppLayout` mobilde menüyü drawer olarak açar
- Playwright kurulumu ve tek "uygulama açılıyor" testi

**Kabul kriterleri:** `docker compose up -d mssql && dotnet test && cd web && npm test` tek seferde yeşil; boş uygulama tarayıcıda açılıyor; CI (onaylanırsa) yeşil.

---

## Faz 1 — Tanıtım sayfası, kimlik doğrulama ve admin paneli

**Amaç:** Herkese açık tanıtım sayfası → giriş → panel akışı; güvenli giriş ve token yönetimi; SystemAdmin'in şirket ve kullanıcı oluşturduğu admin paneli. Üyelik sistemi yoktur (K-031, K-032).

**Başlamadan sorulacaklar**
> Verilmiş kararlar: kayıt ol yok, şirket ve kullanıcıları admin ekler, şirket içinde herkes eşit yetkili (K-031, K-032); sistem mailleri uygulamanın SMTP hesabından (K-025).

1. Admin'in verdiği geçici şifre ilk girişte zorunlu olarak değiştirilsin mi? (metinde yok — yeni; öneri: evet, geçici şifre admin'in de bildiği bir şifre olduğu için)
2. Hesap kilitleme (ör. 5 hatalı denemede 15 dk) eklensin mi, yoksa sadece rate limiting mi? (öneri: sadece rate limiting; kilitleme saldırganın kullanıcıyı kilitlemesine imkân verir)
3. Admin, bir şirketin verisini destek amacıyla görebilsin mi ("şirket adına giriş")? (metinde yok — yeni; öneri: hayır)
4. Ürün adı (Mürekkep), slogan ve logo hazır (K-042). Tanıtım metinleri ve iletişim bilgilerini (e-posta, telefon) kullanıcıdan iste; hazır değilse yer tutucu metinle yap ve `content.ts`'de işaretle.
> Uygulama ikonu hazır: `docs/assets/icons/` (K-043); bağlanışı `02-MIMARI.md` §12.1.

**Backend işleri**
- Entity'ler: `Company` (IsActive dahil), `User` (Email, PasswordHash, Role [CompanyUser|SystemAdmin], CompanyId, IsActive, SecurityStamp), `RefreshToken` (TokenHash, FamilyId, ExpiresAt, RevokedAt, ReplacedById, CreatedByIp, ClientType), `PasswordResetToken`
- Seed: SystemAdmin hesabı (bilgiler ortam değişkeninden)
- Uç noktalar:
  - `POST /auth/login`, `POST /auth/refresh`, `POST /auth/logout`, `GET /auth/me`
  - `POST /auth/change-password`, `POST /auth/forgot-password`, `POST /auth/reset-password` (sistem SMTP'si)
  - `GET/PUT /company` (şirket kullanıcısı kendi şirketini görür/düzenler)
  - Admin (`SystemAdmin` politikası): `GET/POST /admin/companies`, `GET/PUT /admin/companies/{id}`, `POST /admin/companies/{id}/deactivate|activate`, `GET/POST /admin/companies/{id}/users`, `POST /admin/users/{id}/deactivate|activate`, `POST /admin/users/{id}/reset-password`
- `JwtTokenService`, `RefreshTokenService` (rotasyon + aile iptali), `SessionValidationMiddleware` (security stamp + şirket aktif mi), rate limiter
- `SystemMailSender` + şifre sıfırlama
- `TenantInterceptor` + global query filter altyapısı

**Frontend işleri**
- `features/tanitim`: `/` tanıtım sayfası (`01-PROJE-TANIMI.md` §3.1) — üst bant + "Giriş yap"/"Panele git", ana mesaj, özellikler, nasıl çalışır, iletişim bilgileri, alt bilgi; içerik `content.ts`'de; `PublicLayout`
- `features/auth`: `/giris` Giriş, Çıkış, Şifre değiştir, Şifremi unuttum, Şifre sıfırla (kayıt ol sayfası yok)
- `features/panel`: `/panel` ana ekran iskeleti — hızlı işlem butonları ve kart yerleri (rakamlar Faz 7'de dolar)
- `baseQueryWithReauth` (mutex'li refresh), açılışta sessiz refresh, `RequireAuth`, `RequireAdmin`
- `features/company`: Şirket bilgileri (görüntüle/düzenle)
- `features/admin`: ayrı `AdminLayout`; şirketler tablosu (arama, aktif/pasif filtresi), şirket oluştur/düzenle, şirket detayında kullanıcılar (ekle, pasifleştir, şifre sıfırla)
- Girişten sonra SystemAdmin `/admin`'e, şirket kullanıcısı `/panel`'e yönlenir; giriş yapmadan `/panel/...`'e gelen kullanıcı `/giris`'e gider, girişten sonra o sayfaya döner

**Testler**
- Birim: VKN/TCKN doğrulayıcıları (geçerli/geçersiz örnekler); şifre politikası validator'ı; refresh rotasyonu; tekrar kullanılan refresh token'ın aileyi iptal etmesi
- Entegrasyon:
  - Admin şirket oluşturur → kullanıcı ekler → kullanıcı giriş yapabilir; aynı e-posta ile ikinci kullanıcı `409`
  - Giriş/refresh/logout akışı; süresi dolmuş access token `401`; yanlış imzalı token `401`; `alg=none` token `401`
  - Aynı kullanıcı iki cihazdan aynı anda çalışabilir
  - Pasifleştirilen kullanıcının mevcut access token'ı bir sonraki istekte `401`; pasif şirketin kullanıcıları giriş yapamaz ve mevcut oturumları düşer
  - Şirket kullanıcısı `/admin/*` uçlarına `403`; SystemAdmin şirket uç noktalarına (`/cariler` vb.) `403`
  - A şirketinin kullanıcısı B şirketinin bilgilerini göremez/düzenleyemez
  - Admin'in şifre sıfırlaması kullanıcının tüm oturumlarını düşürür
  - Login rate limit aşılınca `429`
  - Şifre sıfırlama: mail Mailpit'e düşer; token tek kullanımlık, 30 dk sonra geçersiz; sıfırlama sonrası eski access/refresh token'lar `401`; kayıtlı olmayan e-postada da aynı yanıt
- Frontend: reauth akışı (MSW ile 401 → refresh → tekrar), rol bazlı yönlendirme, admin formları doğrulamaları; tanıtım sayfası API çağrısı yapmadan render olur, giriş durumuna göre "Giriş yap"/"Panele git" gösterir; iletişim bağlantıları doğru `mailto:`/`tel:` değerlerini içerir
- E2E: tanıtım sayfası → "Giriş yap" → admin girer → şirket oluşturur → kullanıcı ekler → çıkar → kullanıcı girer → `/panel` açılır → şifresini değiştirir; tanıtım sayfası 375 px genişlikte düzgün görünür

**Kabul kriterleri:** Token güvenliği tablosundaki (`02-MIMARI.md` §3) her satır en az bir testle doğrulanmış; admin panelinden açılan bir şirket uçtan uca kullanılabiliyor.

---

## Faz 2 — Cari kartlar

**Başlamadan sorulacaklar**
1. Aynı şirkette aynı vergi numarasıyla ikinci cari engellensin mi? (öneri: evet, veritabanında benzersiz indeks; XML eşleştirmesi buna dayanır)
2. Cariye "tür" alanı (müşteri/tedarikçi) eklensin mi? (metinde yok; öneri: hayır, cari her iki yönde çalışır; filtre hareketlerden yapılır)
3. Birden fazla e-posta adresi (ör. muhasebe@, satin@) desteklensin mi? (öneri: evet, virgülle ayrılmış liste — mail gönderiminde işe yarar)
> Cevaplar: K-055 (engellenir), K-056 (tür alanı yok), K-057 (tek e-posta).

**Backend:** `Cari` entity (Ünvan*, VergiNo*, VergiDairesi, Email (tek adres, K-057), Telefon, Adres, İl, İlçe, YetkiliKisi, Not, IsActive, Currency=TRY), CRUD + arama (ünvan/vergi no, Türkçe duyarsız: kolon collation `Turkish_100_CI_AI`), sayfalama, pasifleştirme (hareketi olan cari silinemez).
**Frontend:** `features/cariler`: liste (arama, sayfalama, xs'de kart görünümü), ekle/düzenle formu, detay sayfası (bakiye ve hareketler sekmesi Faz 4'te dolacak).

**Testler**
- Birim: `CreateCariValidator` — sadece ünvan ve vergi no zorunlu; geçersiz VKN/TCKN reddedilir; opsiyonel e-posta doğruysa kabul
- Entegrasyon: CRUD; aynı vergi no `409` (karar 1'e göre); A şirketi B şirketinin carisini göremez/düzenleyemez (`404`); "ıİşŞ" içeren ünvan büyük/küçük harf duyarsız bulunur
- Frontend: form doğrulama mesajları; liste arama debounce
**Kabul:** Cari ekleme–listeleme–düzenleme–pasifleştirme uçtan uca çalışıyor.

---

## Faz 3 — Faturalar

**Başlamadan sorulacaklar**
1. Tevkifat ve ÖTV desteklensin mi? (öneri: v1'de tevkifat tutarı alanı + oran; ÖTV yok. e-Arşiv XML'lerinde tevkifat sık görülür, aktarım doğru olsun)
2. Fatura silme: soft delete mi, kalıcı silme mi? (öneri: soft delete — devir ve denetlenebilirlik için; eksi: veritabanı büyür, benzersizlik indeksleri filtreli olmalı)
3. Kalemde iskonto: oran mı tutar mı, ikisi de mi? (öneri: ikisi de, kullanıcı seçer)
4. Fatura numarası otomatik mi üretilsin (satış için), yoksa her zaman elle mi? (öneri: elle — resmi fatura başka sistemde kesiliyor, numara oradan gelir)
5. Birim listesi: sabit liste mi (UBL birim kodları: C62 Adet, KGM Kg, HUR Saat…), serbest metin mi? (öneri: sabit liste + "Diğer")
> Cevaplar: K-058 (tevkifat var, ÖTV yok), K-059 (yumuşak silme), K-060 (iskonto oran veya tutar), K-061 (fatura no elle), K-062 (sabit birim listesi + Diğer).

**Backend**
- `Invoice`, `InvoiceLine`, `InvoiceNote`; hesaplama servisi (`02-MIMARI.md` §5)
- Uç noktalar: liste (filtre: yön, tarih, cari, fatura no), detay, oluştur, güncelle, sil; notlar: ekle/sil
- **Resmi PDF** (K-024): `PUT /invoices/{id}/official-pdf` (yükle/değiştir), `GET` (indir), `DELETE`; `IFileStorage` ile `resmi-faturalar` klasörüne, kalıcı. Doğrulama: `.pdf`, `%PDF-` imzası, ≤ 10 MB. Listede "Resmi PDF var/yok" göstergesi
- Kayıt/güncelleme/silmede ilişkili `CariTransaction` aynı transaction içinde oluşur/güncellenir/silinir
- `InvoiceLine.SearchText` (Türkçe normalize edilmiş açıklama) — Faz 7 araması için, indeksli
- Benzersizlik: (CompanyId, Direction, InvoiceNo) ve (CompanyId, Ettn) — soft delete'e göre filtreli indeks
**Frontend**
- `features/faturalar`: liste (resmi PDF simgesiyle); fatura formu (cari seçici, dinamik kalem tablosu, anlık toplam/KDV dökümü, klavyeyle hızlı satır ekleme); detay (notlar paneli, resmi PDF yükle/görüntüle/değiştir)
- Form mantığı (toplam hesaplama) `hooks/useInvoiceTotals` içinde; backend ile aynı yuvarlama kuralları

**Testler**
- Birim (en kritik): hesaplama servisi için tablo güdümlü testler — çoklu KDV oranı, oran/tutar iskonto, kuruş yuvarlama (ör. 3 × 33,335), %0 KDV, iade faturası; `Money` toplama farklı para birimiyle hata
- Birim: satış → Borç, alış → Alacak, satış iade → Alacak, alış iade → Borç
- Entegrasyon: resmi PDF — geçerli PDF yüklenir/indirilir; uzantısı .pdf olan ama içeriği PDF olmayan dosya `400`; 10 MB üstü `413`; başka şirketin faturasına yükleme `404`; temizlik job'ı resmi PDF'i silmez
- Entegrasyon: fatura kaydı cari hareketi oluşturur; güncelleme tutarı değiştirir; silme hareketi kaldırır; aynı fatura no `409`; istemcinin gönderdiği yanlış toplam dikkate alınmaz; kiracı izolasyonu; not ekleme toplamı değiştirmez
- Frontend: `useInvoiceTotals` backend ile aynı örneklerde aynı sonucu verir (aynı test verisi JSON olarak paylaşılır); kalem ekle/sil
**Kabul:** Elle alış ve satış faturası girilip carinin hareketlerinde doğru yönde görünüyor.

---

## Faz 4 — Diğer cari hareketler ve bakiye

**Başlamadan sorulacaklar**
> Verilmiş karar: çek ve senet sade tutulur — hareket olarak girilir (no, banka, vade), portföy/durum takibi yok (K-035).

1. ~~Kasa/banka hesapları ayrı takip edilsin mi?~~ → Hayır, sadece ödeme şekli alanı (K-064)

**Backend:** Tahsilat, Ödeme (ödeme şekli: Nakit / Banka dekontu – Havale/EFT / Kredi kartı), Alınan/Verilen Çek, Alınan/Verilen Senet, Borç/Alacak Dekontu uç noktaları (`01-PROJE-TANIMI.md` §5). Cari bakiye sorgusu (tarih itibarıyla), cari hareket listesi (yürüyen bakiye ile). `CariBusinessRules.EnsureCanBeDeletedAsync` Faz 3'te dolduruldu (hareketi olan cari silinemez → `409 CARI_HAS_TRANSACTIONS`); Faz 4'te eklenen hareket türleri de aynı `CariTransactions` tablosuna yazıldığı için kural ek iş gerektirmez. Faz 3'teki sade hareket listesi (`GET /cariler/{id}/transactions`) yürüyen bakiye ile genişletilir.
**Frontend:** `features/hareketler`: her tür için form (ortak bileşen + türe özel alanlar), cari detayında "Hareketler" sekmesi (yürüyen bakiye, B/A gösterimi), hızlı "Tahsilat al / Ödeme yap" düğmeleri.

**Testler**
- Birim: her hareket türü doğru Borç/Alacak yönünü üretir (tüm tablo); bakiye işareti → B/A gösterimi
- Entegrasyon: senaryo — satış faturası 1.000 + tahsilat 400 + alınan çek 300 → bakiye 300 (B); alış faturası 500 + ödeme 500 → 0; tarih itibarıyla bakiye doğru; yürüyen bakiye sırası (tarih, sonra oluşturulma sırası); kiracı izolasyonu
- Frontend: hareket formları doğrulama; B/A gösterimi
**Kabul:** Bir cari için tüm hareket türleri girilip bakiye elle hesaplananla aynı çıkıyor.

---

## Faz 5 — Dönem sonu devir

**Başlamadan sorulacaklar**
> Verilmiş kararlar: devir sadece manuel; otomatik 1 Ocak devri yok (K-036). Devri yapılmamış yıl için hatırlatma gösterilir (K-037).

1. ~~Eski yıla hareket girilince devir ne olsun?~~ → "Güncel değil" uyarısı + "Yeniden hesapla" (K-065)
2. ~~Bakiyesi sıfır olan cariler için devir kaydı?~~ → Hayır (K-066)
3. ~~Dönem kilidi?~~ → v1'de yok (K-067)

**Backend:** `CarryOver` entity, `RunCarryOverCommand(year)` (idempotent, şirket kilidi), `RecalculateCarryOverCommand(year)` (zincirleme), `SetManualCarryOverCommand(cariId, year, amount, dc)`, `TransactionChangedEvent` → `IsStale` işaretleme, `GetCarryOverStatusQuery(year)` (devir yapıldı mı, güncel mi). Arka plan işi yok.
**Frontend:** `features/devir`: yıl seçimi, "Devir yap", güncel olmayan devirler için uyarı bandı + "Yeniden hesapla", elle devir girişi tablosu (önceki yıl verisi olmayan cariler için); **devir hatırlatması** (K-037): girişten sonra ve ekstre ekranında "{yıl} devri henüz yapılmadı" uyarısı + "Devir yap" düğmesi.

**Testler**
- Birim: devir yönü (pozitif bakiye → Borç, negatif → Alacak); sıfır bakiye kuralı
- Entegrasyon:
  - 2026 hareketleri → 2027 devri doğru tutar/yön
  - İki kez çalıştırma tek kayıt üretir (idempotent)
  - Devirden sonra 2026'ya hareket eklenir → 2027 devri `IsStale`; yeniden hesapla → doğru tutar, `IsStale=false`
  - Zincir: 2025 değişirse 2026 ve 2027 devirleri güncellenir
  - Elle girilen devir yeniden hesaplamada onaysız ezilmez
  - Önceki yıl verisi yokken elle devir girilebilir ve ekstrenin ilk satırı olur
  - Eşzamanlı iki devir isteği çift kayıt üretmez
  - Devir yapılmamış yıl için durum sorgusu "yapılmadı" döner; hatırlatma sadece önceki yılda hareketi olan şirkette çıkar; devir yapılınca durum "yapıldı" olur
- Frontend: stale uyarı bandının görünmesi; devir hatırlatmasının devir yapılmamışken görünmesi, devir yapılınca kaybolması, önceki yılda hareketi olmayan şirkette hiç çıkmaması
**Kabul:** Yukarıdaki tüm senaryolar entegrasyon testinde yeşil.

---

## Faz 6 — PDF, cari ekstre, toplu ZIP, dosya depolama

**Başlamadan sorulacaklar**
> Verilmiş kararlar: saklama süreleri 7/30 gün, resmi PDF kalıcı, günlük yedek (K-021); sistem fatura PDF'i üretmez (K-024).

1. ~~PDF başlığında şirket logosu olsun mu?~~ → **Cevaplandı: K-068** (evet, şirket ayarlarından)
2. ~~ZIP içinde hangi cariler?~~ → **Cevaplandı: K-069** (o yıl devri veya hareketi olanlar)

**Backend:** `IFileStorage` + `LocalFileStorage`, `StoredFile`, `GET /files/{id}` (kiracı kontrolü), QuestPDF `CariStatementDocument` (A4, Türkçe karakterler için gömülü font), `GET /cariler/{id}/statement?year=2026&format=pdf`, `POST /exports/statements-zip {year}` → `ExportJob` + Hangfire → `GET /exports/{id}` durum + indirme, `CleanupExpiredFilesJob` (K-021 saklama tablosu, `02-MIMARI.md` §8).
**Frontend:** Ekstre ekranında "PDF indir"; "Tüm ekstreleri indir (ZIP)" → ilerleme göstergesi (polling) → hazır olunca indir.

**Testler**
- Birim: ekstre veri modeli (devir satırı + hareketler + yürüyen bakiye + toplamlar) — PDF'ten bağımsız test edilir; dosya adı temizleme (`../`, Türkçe karakter, uzun ad)
- Entegrasyon: PDF uç noktası `application/pdf` ve boş olmayan içerik döner; PDF metninde (PdfPig ile) cari ünvanı ve kapanış bakiyesi geçer; ZIP job'ı beklenen sayıda dosya içerir; başka şirketin dosya id'si `404`; temizlik job'ı: 8 günlük ZIP ve 31 günlük import dosyası silinir, 6 günlük ZIP ve resmi PDF silinmez (sahte saatle)
- Frontend: ZIP ilerleme durumları (MSW ile)
**Kabul:** 3 carili test şirketinde ekstre PDF'leri elle kontrol edildi, tutarlar ekrandaki ekstreyle aynı.

---

## Faz 7 — Raporlar, birim fiyat arama ve ana ekran özeti

**Başlamadan sorulacaklar**
1. ~~Rapor listesi onaylanıyor mu?~~ → **Cevaplandı: K-070** (7 rapor onaylandı)
2. ~~Raporlar Excel'e aktarılabilsin mi?~~ → **Cevaplandı: K-071** (evet, ClosedXML)
> Verilmiş karar: ana ekranda satış/alış kartları KDV hariç ve KDV dahil tutarı birlikte gösterir (K-041).

3. ~~Birim fiyat araması eşleşmesi?~~ → **Cevaplandı: K-072** (içerir + normalize kolon)

**Backend:** Her rapor bir Query handler (salt okunur, `AsNoTracking`, projeksiyonla); `GET /reports/{rapor}?…`; birim fiyat arama uç noktası (sonuç + özet istatistikler); **`GET /dashboard/summary`** (`IDashboardReadService`: toplam alacak/borç, bu ay satış/alış — her biri için KDV hariç, KDV ve KDV dahil, 7 gün içinde vadesi gelenler + geçmiş vadeliler, son 5 fatura, devir durumu) — tek istekte.
**Frontend:** `features/panel`: Faz 1'deki iskelete özet kartları, vadesi yaklaşanlar ve son faturalar listeleri; kartlardan ilgili rapora bağlantı; xs'de kartlar alt alta. `features/raporlar`: rapor menüsü, filtre paneli, tablo (md+ DataGrid, xs kart), özet kartları; birim fiyat arama sayfası (arama kutusu, filtreler, min/maks/ortalama/son fiyat kartları).

**Testler**
- Entegrasyon (ana ekran): fixture ile toplam alacak/borç, bu ay satış/alış için KDV hariç, KDV ve KDV dahil tutarlar (iadeler düşülmüş; KDV hariç + KDV = KDV dahil), vade penceresi sınırları (bugün, 7. gün, 8. gün), son 5 faturanın sırası; boş şirkette tüm değerler 0 ve listeler boş; kiracı izolasyonu
- Entegrasyon: her rapor için bilinen bir veri setiyle (seed fixture) beklenen toplamlar; KDV özeti orana göre doğru; birim fiyat araması "ÇİMENTO" ile "çimento"yu bulur, alış/satış filtresi çalışır, ortalama/son fiyat doğru; kiracı izolasyonu
- Performans: 50.000 fatura kalemiyle birim fiyat araması < 1 sn (entegrasyon ortamında ölçüm, eşik bilgi amaçlı)
- Frontend: filtrelerin sorgu parametrelerine doğru yansıması; ana ekran kartlarının yükleniyor/boş/dolu durumları
**Kabul:** Rapor sonuçları elle hesaplanan fixture değerleriyle birebir aynı.

---

## Faz 8 — Hızlı ekleme: e-Arşiv XML ve Excel

**Başlamadan sorulacaklar**
1. ~~Kullanıcıdan gerçek (kişisel bilgileri silinmiş) örnek e-Arşiv ve e-Fatura XML dosyaları iste — test fixture'ı olarak kullanılacak.~~ → bir gerçek e-Arşiv örneği geldi; kişisel bilgiler değiştirilerek `tests/shared/einvoice/earsiv-satis-gercek.xml` yapıldı. Diğer senaryolar (alış, tevkifat, iade, döviz, bozuk, XXE) UBL-TR yapısına göre elle hazırlandı.
2. ~~Tek seferde tek XML mi, çoklu XML/ZIP yükleme mi? (öneri: v1'de tek XML; her biri ayrı onay formu gerektiriyor)~~ → **K-074**
3. ~~XML'de eşleşen cari yoksa: formda "yeni cari" bilgileri dolu gelsin ve fatura kaydedilirken cari de oluşturulsun mu? (öneri: evet, tek onayla)~~ → **K-075**
4. ~~Excel'de hatalı satırlar varken kısmi kayıt: (a) hepsi ya da hiçbiri, (b) sadece geçerli satırlar. (öneri: (a) — metin "onaylayacak ve kayıt için bilgiler API'ye gidecek" diyor; ekranda hatalar zaten düzeltiliyor)~~ → **K-076**
5. ~~Excel'de en fazla kaç satır? (öneri: 2.000)~~ → **K-077**

**Backend**
- `UblTrInvoiceParser`: UBL-TR 2.1 `Invoice`; okunacaklar: `cbc:ID`, `cbc:UUID` (ETTN), `cbc:IssueDate`, `cbc:InvoiceTypeCode`, `cbc:DocumentCurrencyCode`, satıcı/alıcı taraf (VKN/TCKN `schemeID`, ünvan veya ad-soyad, vergi dairesi, adres, e-posta), `cac:InvoiceLine` (miktar + `unitCode`, birim fiyat, ürün adı, iskonto, KDV oranı/tutarı, tevkifat), `cac:LegalMonetaryTotal`, `cbc:Note`
- Güvenlik: `DtdProcessing.Prohibit`, `XmlResolver = null`, en fazla 5 MB, sadece `.xml`
- `POST /imports/invoice-xml/preview` → kaydetmeden `InvoiceDraftDto` (+ uyarılar: cari bulunamadı, ETTN zaten var, toplam farkı); kayıt normal fatura oluşturma ucuyla
- Excel: şablon indirme `GET /imports/cari-excel/template`; `POST /imports/cari-excel/preview` → satırlar + satır bazlı hatalar; `POST /imports/cari-excel/commit` → sunucuda tekrar doğrulama, tek transaction
**Frontend**
- XML: dosya bırakma alanı → önizleme → Faz 3'teki fatura formu dolu açılır → düzenle → kaydet
- Excel: şablon indir; yükle → düzenlenebilir tablo (MUI DataGrid hücre düzenleme, MIT), hatalı hücreler kırmızı + açıklama, satır silme, "Onayla ve kaydet" (hata varken pasif)

**Testler**
- Birim (parser): örnek XML fixture'larıyla — satış/alış yönü tespiti, çok kalemli fatura, birden fazla KDV oranı, iskontolu satır, tevkifatlı fatura, TCKN'li (şahıs) alıcı, dövizli fatura (TL karşılığı uyarısı), bozuk XML → anlamlı hata, DTD/XXE içeren XML reddedilir
- Birim (Excel): boş satırları atlar, başlık sırası farklıysa başlık adıyla eşler, dosya içi tekrar vergi no işaretlenir
- Entegrasyon: preview hiçbir şey kaydetmez; ETTN tekrarı uyarısı; commit'te bir satır geçersizse hiçbiri kaydedilmez (karar 4a); TRY dışı para birimli XML "Sadece TL faturalar desteklenir" hatasıyla reddedilir (K-033)
- Frontend: XML önizlemesinin formu doldurması; Excel tablosunda hata gösterimi ve düzeltince butonun aktifleşmesi
- E2E: XML yükle → formda düzenle → kaydet → faturalar listesinde görünür
**Kabul:** Kullanıcının verdiği gerçek örnek XML'lerin hepsi hatasız forma dökülüyor.

---

## Faz 9 — Mail sistemi

**Başlamadan sorulacaklar**
1. ~~İmza ve şablon düzenleyici: zengin metin (TipTap gibi) mi, düz metin + basit HTML mi? (öneri: TipTap — kalın, link, logo; çıktı sunucuda HTML sanitize edilir)~~ → **K-078**
2. ~~Şirket başına günlük gönderim limiti olsun mu? (metinde yok — yeni; öneri: evet, kötüye kullanıma karşı, ör. günde 200; limit admin panelinden değil koddan)~~ → **K-079**
3. ~~Gönderilen maile CC/BCC olarak şirketin kendisi otomatik eklensin mi? (öneri: isteğe bağlı kutucuk)~~ → **K-080**
> Verilmiş karar: fatura mailinin eki sadece yüklenmiş resmi PDF'tir (K-024).

**Backend:** `MailSettings` (Host, Port, Security, Username, ŞifreliPassword, FromName, FromAddress) — şirket kullanıcıları yönetir; `POST /mail/settings/test`; `MailTemplate` (Tür: Fatura/Ekstre, Konu, Gövde, İmza); `POST /invoices/{id}/send-mail` (resmi PDF yoksa `422 OFFICIAL_PDF_REQUIRED`), `POST /cariler/{id}/statement/send-mail {year}` → önizleme ucu + gönder ucu; `SendMailJob` (3 deneme, üstel bekleme); `MailLogs` listesi.
**Frontend:** `features/mail`: SMTP ayarları (Gmail/Outlook için "uygulama şifresi" yardım metni), test maili, şablon + imza düzenleyici (yer tutucu ekleme menüsü, canlı önizleme), gönderim diyaloğu (alıcılar cari e-postalarından dolu, düzenlenebilir), resmi PDF yoksa "Mail gönder" pasif + "Önce resmi PDF'i yükleyin" ipucu, gönderim geçmişi.

**Testler**
- Birim: şablon motoru — tüm yer tutucular doluyor, değerler HTML-encode ediliyor (`<script>` içeren cari ünvanı), bilinmeyen yer tutucu doğrulama hatası; SMTP şifresi şifrelenip çözülüyor, veritabanında düz metin yok
- Entegrasyon: sahte SMTP sunucusu (smtp4dev veya Testcontainers ile MailHog/Mailpit) ile gerçek gönderim — konu, gövde, imza doğru; fatura mailinin eki yüklenen resmi PDF'in kendisi (bayt bayt aynı); resmi PDF'siz faturada `422 OFFICIAL_PDF_REQUIRED`; ekstre mailinde ekstre PDF'i ekli; hatalı SMTP ayarında `MailLog` hata kaydı; SMTP şifresi API yanıtında hiç dönmez; A şirketi B şirketinin SMTP ayarlarını göremez
- Frontend: yer tutucu ekleme, önizleme, gönderim diyaloğu doğrulama
**Kabul:** Mailpit'te fatura ve ekstre mailleri imzalı ve ekli olarak görülüyor.

**Yapılanlar (2026-12-21):** yukarıdaki iş listesi tamam; ayrıntı `02-MIMARI.md` §10. Faz kapanışında onaylanan ek kararlar (K-081, K-082): SMTP hedef kısıtı (port listesi + özel ağ engeli, SSRF), test maillerinin günlük 200'e sayılması, yeniden deneme aralıkları (1 dk, 5 dk), taslağa imzanın eklenmesi, logonun `{{SirketLogo}}` ile gömülü resim olarak eklenmesi. E2E: `e2e/mail.spec.ts` (geliştirme Mailpit'i; CI'a Mailpit servisi eklendi).

---

## Faz 10 — Sertleştirme, uçtan uca testler, yayına hazırlık

**Başlamadan sorulacaklar**
> Verilmiş karar: günlük yedek (K-021). **Yayın ertelendi (K-083):** 1–4. sorular ve dağıtım, kurulum, yedek işleri kullanıcı yayınlamak isteyene kadar bekler.
> Sunucu konumu da sorulacak: yurt dışındaki sunucu KVKK m.9 kapsamında yurt dışına aktarım sayılabilir.

1. **AS-8 — Yayın ortamı:** `02-MIMARI.md` §13'teki üç adayı (Linux VPS + Docker, Windows sunucu + IIS, Azure) artı/eksi ve **güncel aylık maliyetleriyle** yeniden sun; fiyatları o gün sağlayıcı sitesinden kontrol et. (öneri: Linux VPS + Docker, 4 GB ile başla)
2. SQL Server sürümü: Express 2025 (ücretsiz; 50 GB/veritabanı, ~1,4 GB tampon bellek, SQL Agent yok) mi, Standard (lisanslı) mı, Azure SQL mi? (öneri: Express ile başla, boyut ve bellek izlenir; sınıra yaklaşınca yükselt)
3. Sunucu düzeni: API, web ve SQL Server aynı sunucuda mı, veritabanı ayrı mı? (öneri: başlangıçta aynı sunucu; yük artınca ayır)
4. Yedek saklama süresi ve yeri: günlük tam yedek kaç gün tutulsun, sunucu dışına kopyalansın mı? (öneri: 30 gün, sunucu dışına kopya şart)
5. KVKK: aydınlatma metni, açık rıza ve "verilerimi indir/sil" talepleri nasıl karşılanacak? (metinde yok; yasal gereklilik — kullanıcıyla netleştir)
6. ~~Denetim günlüğü (kim neyi ne zaman değiştirdi, eski/yeni değer) istenir mi? (metinde yok — yeni)~~ → **K-084**

**İşler**
- Güvenlik başlıkları (HSTS, CSP, X-Content-Type-Options), CORS beyaz listesi, tüm sırlar ortam değişkeninden, Data Protection anahtarlarının kalıcılığı
- **Seçilen ortama göre dağıtım** (`02-MIMARI.md` §13):
  - Linux VPS + Docker: üretim Dockerfile'ları (API, nginx'li web), `docker-compose.prod.yml`, nginx ters vekil + Let's Encrypt, güvenlik duvarı (sadece 80/443/SSH), dağıtım betiği (çek → derle → migration → yeniden başlat)
  - Windows + IIS: publish profili, Hosting Bundle, havuz `AlwaysRunning` + `idleTimeout=0` + `preloadEnabled`, URL Rewrite, PowerShell dağıtım betiği
  - Azure: App Service (Always On), Azure SQL, dağıtım (GitHub Actions)
- Adım adım kurulum dokümanı (`docs/KURULUM.md`)
- Yedek betiği: SQL Server tam yedek (Express'te SQL Agent yok → cron/Görev Zamanlayıcı) + dosya deposu kopyası + sunucu dışına kopya + eski yedeklerin silinmesi; geri yükleme provası
- Loglama ve izleme (Serilog → dosya/Seq), hata bildirimleri, çalışma süresi (uptime) kontrolü
- Veritabanı indeks gözden geçirmesi, yavaş sorgular
- Playwright E2E kritik akışlar seti

**Testler**
- E2E (Playwright, gerçek API + test DB):
  1. Tanıtım sayfası → giriş → panel → cari ekle → satış faturası → tahsilat → ekstre PDF indir → panelde toplam alacak güncel
  2. Admin şirket + kullanıcı açar → kullanıcı ilk kez girer
  3. XML ile fatura ekle → resmi PDF yükle → mail gönder (Mailpit)
  4. Excel ile 10 cari aktar
  5. Yıl sonu devir → yeni yıl ekstresi devirle başlar
  6. Pasifleştirilen kullanıcının açık oturumu bir sonraki işlemde düşer
  7. Mobil görünümde (375 px) fatura girişi tamamlanabilir
- Güvenlik: OWASP ZAP temel taraması (veya eşdeğeri); JWT'de `alg=none` ve süresi geçmiş token reddi; IDOR testleri (tüm `{id}` uçlarında başka şirket id'si)
- Yük: 20 eşzamanlı kullanıcıyla fatura listesi ve ekstre (k6) — sonuçlar raporlanır
- Ortam: uygulama/container/havuz yeniden başlatıldıktan sonra Hangfire işleri çalışmaya devam ediyor; yeniden başlatma sonrası SMTP şifresi hâlâ çözülebiliyor (Data Protection anahtarları kalıcı); React'te derin bağlantı (`/faturalar/123`) sayfa yenilemede 404 vermiyor; sunucu yeniden başlayınca tüm servisler kendiliğinden ayağa kalkıyor
- Yedek: alınan yedek boş bir veritabanına geri yüklenip uygulama ona bağlanabiliyor

**Kabul:** Tüm E2E senaryoları yeşil; güvenlik taramasında yüksek seviye bulgu yok; seçilen ortama deneme kurulumu yapıldı ve yedekten geri yükleme denendi.

**Yayından bağımsız kısım (2026-12-22)**
- Bitti: güvenlik başlıkları, CORS, IDOR ve token testleri, 7 kritik E2E akışı (`web/e2e/kritik.spec.ts`, `kimlik.spec.ts`), indeks incelemesi, k6 yük ölçümü (`02-MIMARI.md` §7.2), OWASP ZAP taraması (`tests/security/zap.sh`).
- Taramanın ortaya çıkardığı ve düzeltilen hatalar (`ScanFindingsTests`): aynı anda gelen aynı numaralı faturalar 500 yerine `409` döner (bütün benzersiz indeksler için geçerli); tutar sütununa sığmayan kalem 500 yerine `400`; fontta olmayan karakter (emoji, bozuk kodlama) ekstre PDF'ini engellemez.
- Yayına kalanlar: sorular 1–5, dağıtım, `docs/KURULUM.md`, yedek ve geri yükleme provası, izleme, yeniden başlatma testleri, yayın sunucusunda yük ölçümünün tekrarı.
