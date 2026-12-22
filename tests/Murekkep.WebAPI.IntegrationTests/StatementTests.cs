using System.IO.Compression;
using System.Net;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Application.Features.Files.Commands.CleanupExpiredFiles;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Files;
using Murekkep.Persistence.Contexts;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;
using UglyToad.PdfPig;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// Faz 6: cari ekstre (JSON/PDF), şirket logosu, toplu ekstre ZIP işi, yetkili dosya indirme, gece temizliği,
/// kiracı izolasyonu.
/// </summary>
public sealed class StatementTests(ApiFactory factory) : IAsyncLifetime
{
    /// <summary>1×1 piksel geçerli PNG.</summary>
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private readonly TestApi _api = new(factory);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<string> TokenAsync(string email = "ayse@firma.com", string companyTaxNumber = "1234567890",
        string companyTitle = "Örnek Ticaret A.Ş.")
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken, companyTitle, companyTaxNumber);
        var (_, session) = await _api.CreateReadyUserAsync(admin.AccessToken, companyId, email);
        return session.AccessToken;
    }

    private async Task<Guid> CariAsync(string token, string title, string taxNumber)
    {
        var response = await _api.PostAsync(token, "/api/v1/cariler", new { title, taxNumber, taxOffice = "Kadıköy", city = "İstanbul" });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await TestApi.ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    private async Task TxAsync(string token, Guid cariId, string type, decimal amount, string date, object? extra = null)
    {
        var body = new Dictionary<string, object?> { ["cariId"] = cariId, ["type"] = type, ["date"] = date, ["amount"] = amount };
        if (type is "Collection" or "Payment") body["paymentMethod"] = "Cash";
        if (extra is not null)
            foreach (var p in extra.GetType().GetProperties()) body[p.Name] = p.GetValue(extra);
        var response = await _api.PostAsync(token, "/api/v1/transactions", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
    }

    private static string PdfText(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return string.Concat(document.GetPages().Select(p => p.Text)).Replace(" ", "", StringComparison.Ordinal);
    }

    private static string NoSpace(string s) => s.Replace(" ", "", StringComparison.Ordinal);

    private async Task<(string Token, Guid Deniz)> SeedAsync()
    {
        var token = await TokenAsync();
        var deniz = await CariAsync(token, "Çağ Deniz Gıda Ltd. Şti.", "1111111114");
        await TxAsync(token, deniz, "DebitNote", 1000m, "2025-11-11");
        var invoice = await _api.PostAsync(token, "/api/v1/invoices", new
        {
            cariId = deniz, direction = "Sales", kind = "Normal", invoiceNo = "SAT2026-1", invoiceDate = "2026-02-01", dueDate = "2026-03-01",
            lines = new[] { new { description = "Un", quantity = 1, unitCode = "C62", unitPrice = 500m, discountType = "None", discountValue = 0, vatRate = 0 } },
        });
        invoice.StatusCode.Should().Be(HttpStatusCode.Created);
        await TxAsync(token, deniz, "Collection", 1200.50m, "2026-02-10", new { description = "Nakit tahsilat" });
        await TxAsync(token, deniz, "ReceivedCheque", 400m, "2026-03-01",
            new { dueDate = "2026-06-01", instrument = new { number = "CK-77", bankName = "Ziraat" } });
        await TxAsync(token, deniz, "DebitNote", 5m, "2027-01-02"); // sonraki yıl, ekstreye girmez
        return (token, deniz);
    }

    [Fact]
    public async Task Ekstre_devir_hareketler_yuruyen_bakiye_ve_toplamlari_doner()
    {
        var (token, deniz) = await SeedAsync();

        var response = await _api.GetAsync(token, $"/api/v1/cariler/{deniz}/statement?year=2026");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var s = await TestApi.ReadJsonAsync(response);
        s.GetProperty("openingBalance").GetDecimal().Should().Be(1000m);
        var rows = s.GetProperty("rows").EnumerateArray().ToList();
        rows.Select(r => r.GetProperty("balance").GetDecimal()).Should().Equal(1500m, 299.50m, -100.50m);
        rows[0].GetProperty("documentNo").GetString().Should().Be("SAT2026-1");
        rows[0].GetProperty("dueDate").GetString().Should().Be("2026-03-01");
        rows[2].GetProperty("documentNo").GetString().Should().Be("CK-77");
        s.GetProperty("totalDebit").GetDecimal().Should().Be(1500m);
        s.GetProperty("totalCredit").GetDecimal().Should().Be(1600.50m);
        s.GetProperty("closingBalance").GetDecimal().Should().Be(-100.50m);
        s.GetProperty("company").GetProperty("title").GetString().Should().Be("Örnek Ticaret A.Ş.");

        // Kapanış bakiyesi, carinin yıl sonuna kadarki bakiyesiyle aynı.
        var balance = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{deniz}/balance?asOf=2026-12-31"));
        balance.GetProperty("balance").GetDecimal().Should().Be(-100.50m);
    }

    [Fact]
    public async Task Ekstre_pdf_dosyasi_unvan_ve_kapanis_bakiyesini_icerir()
    {
        var (token, deniz) = await SeedAsync();

        var response = await _api.GetAsync(token, $"/api/v1/cariler/{deniz}/statement?year=2026&format=pdf");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        response.Content.Headers.ContentDisposition!.FileNameStar.Should().Be("Ekstre-2026-Cag-Deniz-Gida-Ltd-Sti.pdf");
        var bytes = await response.Content.ReadAsByteArrayAsync(Ct);
        bytes.Length.Should().BeGreaterThan(1000);

        var text = PdfText(bytes);
        text.Should().Contain(NoSpace("Çağ Deniz Gıda Ltd. Şti."), "Türkçe karakterler gömülü fontla korunur");
        text.Should().Contain(NoSpace("CARİ HESAP EKSTRESİ"));
        text.Should().Contain(NoSpace("Kapanış bakiyesi:"));
        text.Should().Contain(NoSpace("100,50 (A) TL"));
        text.Should().Contain("1.000,00").And.Contain("SAT2026-1").And.Contain("CK-77").And.Contain("Nakittahsilat");
        text.Should().NotContain("5,00", "sonraki yılın hareketi ekstreye girmez");
    }

    [Fact]
    public async Task Logo_yuklenir_pdf_basliginda_gorunur_ve_kaldirilabilir()
    {
        var (token, deniz) = await SeedAsync();

        var company = await TestApi.ReadJsonAsync(await _api.GetAsync(token, "/api/v1/company"));
        company.GetProperty("hasLogo").GetBoolean().Should().BeFalse();
        var logoDir = Path.Combine(factory.StorageRoot, company.GetProperty("id").GetGuid().ToString(), "sirket");
        string[] LogoFiles() => Directory.Exists(logoDir) ? Directory.GetFiles(logoDir, "logo-*") : [];
        (await _api.GetAsync(token, "/api/v1/company/logo")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var upload = await _api.PutFileAsync(token, "/api/v1/company/logo", Png, "../../logo.png", "image/png");
        upload.StatusCode.Should().Be(HttpStatusCode.OK, await upload.Content.ReadAsStringAsync(Ct));
        (await TestApi.ReadJsonAsync(upload)).GetProperty("hasLogo").GetBoolean().Should().BeTrue();

        var logo = await _api.GetAsync(token, "/api/v1/company/logo");
        logo.StatusCode.Should().Be(HttpStatusCode.OK);
        logo.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        (await logo.Content.ReadAsByteArrayAsync(Ct)).Should().Equal(Png);

        var pdf = await (await _api.GetAsync(token, $"/api/v1/cariler/{deniz}/statement?year=2026&format=pdf")).Content.ReadAsByteArrayAsync(Ct);
        using (var document = PdfDocument.Open(pdf))
            document.GetPage(1).GetImages().Should().NotBeEmpty();

        // Değiştirince eski dosya diskten silinir.
        (await _api.PutFileAsync(token, "/api/v1/company/logo", Png, "yeni.png", "image/png")).StatusCode.Should().Be(HttpStatusCode.OK);
        LogoFiles().Should().ContainSingle();

        (await _api.DeleteAsync(token, "/api/v1/company/logo")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _api.GetAsync(token, "/api/v1/company/logo")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        LogoFiles().Should().BeEmpty();
        var plain = await (await _api.GetAsync(token, $"/api/v1/cariler/{deniz}/statement?year=2026&format=pdf")).Content.ReadAsByteArrayAsync(Ct);
        using (var document = PdfDocument.Open(plain))
            document.GetPage(1).GetImages().Should().BeEmpty();
    }

    [Fact]
    public async Task Logo_sadece_png_jpg_ve_en_fazla_1_MB()
    {
        var token = await TokenAsync();
        var fake = await _api.PutFileAsync(token, "/api/v1/company/logo", "%PDF-1.4 sahte"u8.ToArray(), "logo.png", "image/png");
        fake.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ErrorCodeAsync(fake)).Should().Be("INVALID_LOGO");

        var big = new byte[1024 * 1024 + 1];
        Png.CopyTo(big, 0);
        var tooLarge = await _api.PutFileAsync(token, "/api/v1/company/logo", big, "buyuk.png", "image/png");
        tooLarge.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        (await TestApi.ErrorCodeAsync(tooLarge)).Should().Be("LOGO_TOO_LARGE");
    }

    [Fact]
    public async Task Toplu_ZIP_o_yil_hareketi_veya_devri_olan_carileri_icerir_ve_indirilir()
    {
        var token = await TokenAsync();
        var hareketli = await CariAsync(token, "Ahmet Ticaret", "1111111114");
        var devreden = await CariAsync(token, "Bora Ltd.", "2222222224");
        var kapanan = await CariAsync(token, "Cem A.Ş.", "3333333339");
        await CariAsync(token, "Hareketsiz Ltd.", "1234567890");
        await TxAsync(token, hareketli, "DebitNote", 10m, "2026-05-05");
        await TxAsync(token, devreden, "CreditNote", 75m, "2025-05-05");
        await TxAsync(token, kapanan, "DebitNote", 30m, "2025-01-01");
        await TxAsync(token, kapanan, "CreditNote", 30m, "2025-02-01");

        var start = await _api.PostAsync(token, "/api/v1/exports/statements-zip", new { year = 2026 });
        start.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var jobId = (await TestApi.ReadJsonAsync(start)).GetProperty("id").GetGuid();

        var job = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/exports/{jobId}"));
        job.GetProperty("status").GetString().Should().Be("Completed");
        job.GetProperty("total").GetInt32().Should().Be(2);
        job.GetProperty("processed").GetInt32().Should().Be(2);
        job.GetProperty("fileName").GetString().Should().Be("Ekstreler-2026-Ornek-Ticaret-A-S.zip");
        var fileId = job.GetProperty("fileId").GetGuid();

        var download = await _api.GetAsync(token, $"/api/v1/files/{fileId}");
        download.StatusCode.Should().Be(HttpStatusCode.OK);
        download.Content.Headers.ContentType!.MediaType.Should().Be("application/zip");
        await using var zipStream = await download.Content.ReadAsStreamAsync(Ct);
        using var zip = new ZipArchive(zipStream, ZipArchiveMode.Read);
        zip.Entries.Select(e => e.FullName).Should().Equal("Ekstre-2026-Ahmet-Ticaret.pdf", "Ekstre-2026-Bora-Ltd.pdf");

        await using var entry = await zip.Entries[1].OpenAsync(Ct);
        using var buffer = new MemoryStream();
        await entry.CopyToAsync(buffer, Ct);
        PdfText(buffer.ToArray()).Should().Contain("Bora").And.Contain(NoSpace("75,00 (A) TL"));

        // ZIP 7 gün saklanır (K-021).
        await using var scope = factory.Services.CreateAsyncScope();
        var stored = scope.ServiceProvider.GetRequiredService<AppDbContext>().StoredFiles.IgnoreQueryFiltersForTest().Single(f => f.Id == fileId);
        stored.Kind.Should().Be(StoredFileKind.Zip);
        stored.ExpiresAt.Should().BeCloseTo(stored.CreatedAt.AddDays(7), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Hareketi_olmayan_yilda_ZIP_dosyasiz_tamamlanir()
    {
        var token = await TokenAsync();
        await CariAsync(token, "Ahmet Ticaret", "1111111114");
        var job = await TestApi.ReadJsonAsync(await _api.PostAsync(token, "/api/v1/exports/statements-zip", new { year = 2026 }));
        job.GetProperty("status").GetString().Should().Be("Completed");
        job.GetProperty("total").GetInt32().Should().Be(0);
        job.GetProperty("fileId").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Theory]
    [InlineData("/api/v1/cariler/{0}/statement?year=1999")]
    [InlineData("/api/v1/cariler/{0}/statement?year=2100&format=pdf")]
    public async Task Gecersiz_yil_reddedilir(string url)
    {
        var token = await TokenAsync();
        var cari = await CariAsync(token, "Ahmet Ticaret", "1111111114");
        (await _api.GetAsync(token, string.Format(System.Globalization.CultureInfo.InvariantCulture, url, cari)))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _api.PostAsync(token, "/api/v1/exports/statements-zip", new { year = 1999 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Baska_sirketin_dosyasi_isi_ve_ekstresi_404()
    {
        var (tokenA, deniz) = await SeedAsync();
        var job = await TestApi.ReadJsonAsync(await _api.PostAsync(tokenA, "/api/v1/exports/statements-zip", new { year = 2026 }));
        var jobId = job.GetProperty("id").GetGuid();
        var fileId = job.GetProperty("fileId").GetGuid();
        await _api.PutFileAsync(tokenA, "/api/v1/company/logo", Png, "logo.png", "image/png");

        var tokenB = await TokenAsync("mehmet@b.com", "3333333339", "B Şirketi");
        (await _api.GetAsync(tokenB, $"/api/v1/files/{fileId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.GetAsync(tokenB, $"/api/v1/exports/{jobId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.GetAsync(tokenB, $"/api/v1/cariler/{deniz}/statement?year=2026")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.GetAsync(tokenB, $"/api/v1/cariler/{deniz}/statement?year=2026&format=pdf")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.GetAsync(tokenB, "/api/v1/company/logo")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // B'nin ZIP'i A'nın carilerini içermez.
        var jobB = await TestApi.ReadJsonAsync(await _api.PostAsync(tokenB, "/api/v1/exports/statements-zip", new { year = 2026 }));
        jobB.GetProperty("total").GetInt32().Should().Be(0);

        (await _api.GetAsync(tokenA, $"/api/v1/files/{fileId}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Temizlik_8_gunluk_ZIP_ve_31_gunluk_importu_siler_6_gunluk_ZIP_resmi_PDF_ve_logoyu_silmez()
    {
        var token = await TokenAsync();
        await _api.PutFileAsync(token, "/api/v1/company/logo", Png, "logo.png", "image/png");
        var now = DateTime.UtcNow;

        var files = new Dictionary<string, Guid>();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var companyId = db.Companies.Select(c => c.Id).Single(id => db.StoredFiles.IgnoreQueryFiltersForTest().Any(f => f.CompanyId == id));
            StoredFile Make(string name, StoredFileKind kind, int ageDays)
            {
                var created = now.AddDays(-ageDays);
                var path = $"{companyId}/2026/test/{name}";
                var full = Path.Combine(factory.StorageRoot, path);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, name);
                var file = new StoredFile
                {
                    Id = Guid.CreateVersion7(), CompanyId = companyId, Kind = kind, Path = path, FileName = name,
                    ContentType = "application/octet-stream", Size = name.Length, ExpiresAt = FileRetention.ExpiresAt(kind, created),
                };
                files[name] = file.Id;
                return file;
            }

            db.StoredFiles.AddRange(
                Make("zip-8.zip", StoredFileKind.Zip, 8),
                Make("zip-6.zip", StoredFileKind.Zip, 6),
                Make("import-31.xml", StoredFileKind.ImportXml, 31),
                Make("import-29.xml", StoredFileKind.ImportXml, 29),
                Make("resmi-400.pdf", StoredFileKind.OfficialInvoicePdf, 400));
            await db.SaveChangesAsync(Ct);
        }

        // Süresi dolmuş dosya temizlikten önce de indirilemez.
        (await _api.GetAsync(token, $"/api/v1/files/{files["zip-8.zip"]}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.GetAsync(token, $"/api/v1/files/{files["zip-6.zip"]}")).StatusCode.Should().Be(HttpStatusCode.OK);

        await using (var scope = factory.Services.CreateAsyncScope())
            (await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CleanupExpiredFilesCommand(), Ct)).Should().Be(2);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var remaining = scope.ServiceProvider.GetRequiredService<AppDbContext>().StoredFiles.IgnoreQueryFiltersForTest()
                .Select(f => f.FileName).ToList();
            remaining.Should().BeEquivalentTo(["zip-6.zip", "import-29.xml", "resmi-400.pdf", "logo.png"]);
        }

        Directory.GetFiles(factory.StorageRoot, "zip-8.zip", SearchOption.AllDirectories).Should().BeEmpty();
        Directory.GetFiles(factory.StorageRoot, "import-31.xml", SearchOption.AllDirectories).Should().BeEmpty();
        (await _api.GetAsync(token, "/api/v1/company/logo")).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
