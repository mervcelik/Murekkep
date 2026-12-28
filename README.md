<div align="center">

<img src="docs/assets/icons/murekkep-icon-192.png" alt="Mürekkep ikonu" width="96">

# Mürekkep

**İşinizin hesabı her zaman elinizde**

Küçük ve orta ölçekli şirketler için çok şirketli, web tabanlı ön muhasebe uygulaması

[![CI](https://github.com/mervcelik/Murekkep/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/mervcelik/Murekkep/actions/workflows/ci.yml)

</div>

Mürekkep, şirketin kestiği ve aldığı faturaları, tahsilat ve ödemeleri, çek ve senetleri cari hesap bazında kayıt altında tutar ve raporlar. Resmi e-Fatura/e-Arşiv **düzenlemez**; GİB entegrasyonu, stok takibi ve döviz dönüşümü yoktur, bütün tutarlar TL'dir.

> **Durum:** Geliştirme aşamasında, henüz yayında değil. Ayrıntılar: [fazlar](docs/03-FAZLAR.md).

![Muhasebe ana ekranı](docs/assets/ekran/panel.png)

<details>
<summary>Diğer ekranlar</summary>

**Faturalar**

![Fatura listesi](docs/assets/ekran/faturalar.png)

**Mobil görünüm**

<img src="docs/assets/ekran/mobil.png" alt="Ana ekranın mobil görünümü" width="300">

Görüntülerdeki firma ve kişiler uydurmadır.

</details>

## Özellikler

- **Cari hesaplar:** cari kartlar, tahsilat, ödeme, çek, senet ve dekont hareketleri, güncel bakiye
- **Faturalar:** alış, satış ve iade faturaları; iskonto, KDV dökümü ve tevkifat; faturaya resmi PDF ekleme
- **Hızlı giriş:** e-Arşiv/e-Fatura XML'inden fatura, Excel şablonundan toplu cari aktarımı
- **Cari ekstre:** tek cari için PDF, bütün cariler için ZIP
- **Yıl sonu devir:** önceki yılın bakiyesini aktarma; eski yıl değişirse uyarı ve yeniden hesaplama
- **Raporlar:** cari bakiye, fatura listesi, aylık özet, KDV özeti, vade raporu ve birim fiyat arama; Excel'e aktarım
- **Mail:** fatura ve ekstreyi şirketin kendi SMTP hesabından, düzenlenebilir şablonlarla gönderme
- **Yönetim paneli:** şirket ve kullanıcı yönetimi. Her şirket sadece kendi verisini görür; sistem yöneticisi muhasebe verilerine erişemez

## Teknolojiler

| Katman | Kullanılanlar |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API, MediatR, FluentValidation, AutoMapper, EF Core, Hangfire, QuestPDF, MailKit, ClosedXML, Serilog |
| Veritabanı | Microsoft SQL Server 2025 |
| Frontend | React 19, TypeScript, Vite, Redux Toolkit ve RTK Query, MUI, React Hook Form, Zod |
| Test | xUnit, Testcontainers, Vitest, React Testing Library, MSW, Playwright, k6, OWASP ZAP |

## Kurulum

**Gerekenler:** [.NET SDK 10](https://dotnet.microsoft.com/download), [Node.js 22+](https://nodejs.org), [Docker](https://www.docker.com/products/docker-desktop/). Komutlar PowerShell içindir ve kök dizinde çalıştırılır.

**1. Depoyu ve ayarları hazırlayın**

```powershell
git clone https://github.com/mervcelik/Murekkep.git
cd Murekkep
Copy-Item .env.example .env
dotnet tool restore
npm --prefix web ci
```

`.env` içindeki değerler sadece yerel geliştirme içindir; şifreleri kendinize göre değiştirin. Bu dosya git'e girmez.

**2. Veritabanını ve test mail sunucusunu başlatın**

```powershell
docker compose up -d mssql mailpit
```

**3. API'yi başlatın**

API ayarlarını ortam değişkenlerinden okur. İlk komut `.env` dosyasını açık olan terminale yükler.

```powershell
Get-Content .env | Where-Object { $_ -match '^[A-Za-z_]+=' } | ForEach-Object { $k, $v = $_ -split '=', 2; Set-Item "env:$k" $v }
dotnet ef database update -p src/Murekkep/Murekkep.Persistence -s src/Murekkep/Murekkep.WebAPI
dotnet run --project src/Murekkep/Murekkep.WebAPI
```

**4. İkinci bir terminalde web uygulamasını başlatın**

```powershell
npm --prefix web run dev
```

| Adres | İçerik |
|---|---|
| http://localhost:5173 | Web uygulaması |
| http://localhost:5080 | API |
| http://localhost:8025 | Mailpit: geliştirmede gönderilen mailler |

İlk açılışta `.env` içindeki `SystemAdmin__Email` ve `SystemAdmin__Password` ile bir yönetici hesabı oluşur. Şirketler ve kullanıcılar bu hesapla açılır.

### Demo verisi

API çalışırken aşağıdaki komut uydurma bir firma, bir kullanıcı, 15 cari ve bunların fatura ve ödemelerini ekler. Giriş bilgileri [betiğin](tests/demo/demo-veri.mjs) başındadır.

```powershell
node --env-file=.env tests/demo/demo-veri.mjs
```

## Testler

Backend entegrasyon testleri ve E2E için Docker açık olmalıdır.

```powershell
# Backend: birim, mimari ve entegrasyon testleri
dotnet test --solution Murekkep.slnx

# Frontend
npm --prefix web run lint
npm --prefix web run typecheck
npm --prefix web run test

# Uçtan uca (ilk seferde: npx --prefix web playwright install chromium)
npm --prefix web run test:e2e
```

Aynı kontroller her push'ta GitHub Actions'ta da çalışır. Yük testi [`tests/load`](tests/load), güvenlik taraması [`tests/security`](tests/security) altındadır.

## Proje yapısı

```text
src/core/        Başka projelerde de kullanılabilecek ortak kod (Core.*)
src/Murekkep/    Domain, Application, Persistence, Infrastructure, WebAPI
web/             React uygulaması (özellik bazlı klasörler) ve E2E testleri
tests/           Backend testleri, yük ve güvenlik testleri, demo verisi
docs/            Gereksinimler, mimari, fazlar ve kararlar
```

## Belgeler

- [Proje tanımı ve iş kuralları](docs/01-PROJE-TANIMI.md)
- [Mimari](docs/02-MIMARI.md)
- [Fazlar](docs/03-FAZLAR.md)
- [Kararlar](docs/04-KARARLAR.md)

## Lisans

Bu depo için henüz bir lisans belirlenmemiştir. Kullanılan MediatR, AutoMapper ve QuestPDF kütüphanelerinin kendi lisans koşulları vardır; ticari kullanımdan önce kontrol edin.
