using System.Net;
using System.Text;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Application.Features.Files.Commands.CleanupExpiredFiles;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Persistence.Contexts;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// Faturalar (Faz 3): sunucu tarafı hesaplama, cari hareketi senkronu, benzersizlik, notlar, resmi PDF, kiracı izolasyonu.
/// </summary>
public sealed class InvoiceTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<string> CompanyUserTokenAsync(string email = "ayse@firma.com", string companyTaxNumber = "1234567890")
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken, $"Şirket {email}", companyTaxNumber);
        var (_, session) = await _api.CreateReadyUserAsync(admin.AccessToken, companyId, email);
        return session.AccessToken;
    }

    private async Task<Guid> CreateCariAsync(string token, string title = "Deniz Gıda Ltd.", string taxNumber = "1111111114")
    {
        var response = await _api.PostAsync(token, "/api/v1/cariler", new { title, taxNumber });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await TestApi.ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    /// <summary>3 × 33,335 (%20) + 1 × 100 (%10 iskonto, %10 KDV) → genel toplam 219,01.</summary>
    private static object InvoiceBody(Guid cariId, string direction = "Sales", string invoiceNo = "ABC2026000000001",
        string kind = "Normal", decimal secondLinePrice = 100m, object? extra = null) => new
    {
        cariId,
        direction,
        kind,
        invoiceNo,
        invoiceDate = "2026-12-01",
        dueDate = "2026-12-31",
        lines = new object[]
        {
            new { description = "Kaşar peyniri", quantity = 3, unitCode = "KGM", unitPrice = 33.335m, discountType = "None", discountValue = 0, vatRate = 20 },
            new { description = "Nakliye", quantity = 1, unitCode = (string?)null, unitName = "Sefer", unitPrice = secondLinePrice, discountType = "Rate", discountValue = 10, vatRate = 10 },
        },
        extra,
    };

    private async Task<JsonElement> CreateInvoiceAsync(string token, object body)
    {
        var response = await _api.PostAsync(token, "/api/v1/invoices", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return await TestApi.ReadJsonAsync(response);
    }

    private async Task<JsonElement[]> TransactionsAsync(string token, Guid cariId)
    {
        var response = await _api.GetAsync(token, $"/api/v1/cariler/{cariId}/transactions");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return [.. (await TestApi.ReadJsonAsync(response)).GetProperty("items").EnumerateArray()];
    }

    private static byte[] FakePdf(int size = 2048)
    {
        var bytes = new byte[size];
        Encoding.ASCII.GetBytes("%PDF-1.7\n").CopyTo(bytes, 0);
        for (var i = 9; i < size; i++) bytes[i] = (byte)('a' + i % 26);
        return bytes;
    }

    [Fact]
    public async Task Fatura_kaydi_toplamlari_sunucuda_hesaplar_ve_cari_hareketi_olusturur()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);

        // İstemci yanlış toplam gönderse de dikkate alınmaz.
        var invoice = await CreateInvoiceAsync(token, new
        {
            cariId,
            direction = "Sales",
            kind = "Normal",
            invoiceNo = "ABC2026000000001",
            invoiceDate = "2026-12-01",
            grandTotal = 1m,
            payableTotal = 1m,
            lines = new object[]
            {
                new { description = "Kaşar peyniri", quantity = 3, unitCode = "KGM", unitPrice = 33.335m, discountType = "None", discountValue = 0, vatRate = 20, lineTotal = 5m },
                new { description = "Nakliye", quantity = 1, unitName = "Sefer", unitPrice = 100m, discountType = "Rate", discountValue = 10, vatRate = 10 },
            },
        });

        invoice.GetProperty("grossTotal").GetDecimal().Should().Be(200.01m);
        invoice.GetProperty("discountTotal").GetDecimal().Should().Be(10m);
        invoice.GetProperty("netTotal").GetDecimal().Should().Be(190.01m);
        invoice.GetProperty("vatTotal").GetDecimal().Should().Be(29m);
        invoice.GetProperty("grandTotal").GetDecimal().Should().Be(219.01m);
        invoice.GetProperty("payableTotal").GetDecimal().Should().Be(219.01m);
        invoice.GetProperty("debitCredit").GetString().Should().Be("Debit");
        invoice.GetProperty("cariTitle").GetString().Should().Be("Deniz Gıda Ltd.");

        var lines = invoice.GetProperty("lines").EnumerateArray().ToArray();
        lines[0].GetProperty("unitName").GetString().Should().Be("Kg");
        lines[0].GetProperty("lineTotal").GetDecimal().Should().Be(120.01m);
        lines[1].GetProperty("unitCode").ValueKind.Should().Be(JsonValueKind.Null);
        lines[1].GetProperty("unitName").GetString().Should().Be("Sefer");
        lines[1].GetProperty("lineTotal").GetDecimal().Should().Be(99m);

        var vat = invoice.GetProperty("vatBreakdown").EnumerateArray().ToArray();
        vat.Select(v => v.GetProperty("vatRate").GetInt32()).Should().Equal(10, 20);

        var transactions = await TransactionsAsync(token, cariId);
        transactions.Should().ContainSingle();
        transactions[0].GetProperty("type").GetString().Should().Be("SalesInvoice");
        transactions[0].GetProperty("debitCredit").GetString().Should().Be("Debit");
        transactions[0].GetProperty("amount").GetDecimal().Should().Be(219.01m);
        transactions[0].GetProperty("documentNo").GetString().Should().Be("ABC2026000000001");
        transactions[0].GetProperty("sourceId").GetGuid().Should().Be(invoice.GetProperty("id").GetGuid());
    }

    [Theory]
    [InlineData("Sales", "Normal", "Debit", "SalesInvoice")]
    [InlineData("Purchase", "Normal", "Credit", "PurchaseInvoice")]
    [InlineData("Sales", "Return", "Credit", "SalesReturnInvoice")]
    [InlineData("Purchase", "Return", "Debit", "PurchaseReturnInvoice")]
    public async Task Hareket_yonu_fatura_turune_gore(string direction, string kind, string debitCredit, string type)
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);
        await CreateInvoiceAsync(token, InvoiceBody(cariId, direction, kind: kind));

        var transaction = (await TransactionsAsync(token, cariId)).Single();
        transaction.GetProperty("debitCredit").GetString().Should().Be(debitCredit);
        transaction.GetProperty("type").GetString().Should().Be(type);
    }

    [Fact]
    public async Task Guncelleme_tutari_ve_hareketi_degistirir_silme_hareketi_kaldirir()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);
        var invoice = await CreateInvoiceAsync(token, InvoiceBody(cariId));
        var id = invoice.GetProperty("id").GetGuid();

        // Nakliye 100 → 200: net 180, KDV 18, satır 198 → genel toplam 120,01 + 198 = 318,01
        var update = await _api.PutAsync(token, $"/api/v1/invoices/{id}", InvoiceBody(cariId, secondLinePrice: 200m));
        update.StatusCode.Should().Be(HttpStatusCode.OK, await update.Content.ReadAsStringAsync(Ct));
        var updated = await TestApi.ReadJsonAsync(update);
        updated.GetProperty("grandTotal").GetDecimal().Should().Be(318.01m);
        updated.GetProperty("lines").GetArrayLength().Should().Be(2);

        var detail = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/invoices/{id}"));
        detail.GetProperty("lines").GetArrayLength().Should().Be(2, "eski kalemler silinip yenileri eklenir");

        var transaction = (await TransactionsAsync(token, cariId)).Single();
        transaction.GetProperty("amount").GetDecimal().Should().Be(318.01m);

        // Tek kaleme indir
        var single = new
        {
            cariId,
            direction = "Sales",
            kind = "Normal",
            invoiceNo = "ABC2026000000001",
            invoiceDate = "2026-12-02",
            lines = new object[] { new { description = "Tek kalem", quantity = 2, unitCode = "C62", unitPrice = 50m, discountType = "Amount", discountValue = 10, vatRate = 0 } },
        };
        var reduced = await TestApi.ReadJsonAsync(await _api.PutAsync(token, $"/api/v1/invoices/{id}", single));
        reduced.GetProperty("grandTotal").GetDecimal().Should().Be(90m);
        reduced.GetProperty("lines").GetArrayLength().Should().Be(1);
        var moved = (await TransactionsAsync(token, cariId)).Single();
        moved.GetProperty("amount").GetDecimal().Should().Be(90m);
        moved.GetProperty("date").GetString().Should().Be("2026-12-02");

        // Sil → hareket kalkar, fatura 404, listede görünmez
        (await _api.DeleteAsync(token, $"/api/v1/invoices/{id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await TransactionsAsync(token, cariId)).Should().BeEmpty();
        (await _api.GetAsync(token, $"/api/v1/invoices/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var list = await TestApi.ReadJsonAsync(await _api.GetAsync(token, "/api/v1/invoices"));
        list.GetProperty("totalCount").GetInt32().Should().Be(0);

        // K-059: silinen faturanın numarası yeniden kullanılabilir
        await CreateInvoiceAsync(token, InvoiceBody(cariId));
    }

    [Fact]
    public async Task Ayni_yonde_ayni_fatura_no_409_farkli_yonde_serbest()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);
        await CreateInvoiceAsync(token, InvoiceBody(cariId, "Sales", " ABC2026000000001 "));

        var duplicate = await _api.PostAsync(token, "/api/v1/invoices", InvoiceBody(cariId, "Sales", "ABC2026000000001"));
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TestApi.ErrorCodeAsync(duplicate)).Should().Be("INVOICE_NO_EXISTS");

        // Alış faturasında tedarikçinin numarası satışla çakışabilir.
        await CreateInvoiceAsync(token, InvoiceBody(cariId, "Purchase", "ABC2026000000001"));
    }

    [Fact]
    public async Task Ayni_ettn_409()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);
        var ettn = Guid.NewGuid();
        await CreateInvoiceAsync(token, new { cariId, direction = "Purchase", kind = "Normal", invoiceNo = "A1", ettn, invoiceDate = "2026-12-01",
            lines = new object[] { new { description = "X", quantity = 1, unitCode = "C62", unitPrice = 10m, discountType = "None", discountValue = 0, vatRate = 20 } } });

        var duplicate = await _api.PostAsync(token, "/api/v1/invoices", new { cariId, direction = "Purchase", kind = "Normal", invoiceNo = "A2", ettn,
            invoiceDate = "2026-12-01",
            lines = new object[] { new { description = "X", quantity = 1, unitCode = "C62", unitPrice = 10m, discountType = "None", discountValue = 0, vatRate = 20 } } });
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TestApi.ErrorCodeAsync(duplicate)).Should().Be("INVOICE_ETTN_EXISTS");
    }

    [Fact]
    public async Task Gecersiz_fatura_400_alan_hatalariyla()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);

        var response = await _api.PostAsync(token, "/api/v1/invoices", new
        {
            cariId,
            direction = "Sales",
            kind = "Normal",
            invoiceNo = "",
            invoiceDate = "2026-12-10",
            dueDate = "2026-12-01",
            withholdingTenths = 11,
            lines = new object[]
            {
                new { description = "", quantity = 0, unitCode = "XYZ", unitPrice = -1m, discountType = "Rate", discountValue = 150, vatRate = 18 },
                new { description = "İskonto fazla", quantity = 1, unitCode = "C62", unitPrice = 10m, discountType = "Amount", discountValue = 11, vatRate = 20 },
            },
        });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await TestApi.ReadJsonAsync(response)).GetProperty("errors");
        var keys = errors.EnumerateObject().Select(p => p.Name).ToArray();
        keys.Should().Contain(["invoiceNo", "dueDate", "withholdingTenths", "lines[0].description", "lines[0].quantity",
            "lines[0].unitCode", "lines[0].unitPrice", "lines[0].discountValue", "lines[0].vatRate", "lines[1].discountValue"]);

        var noLines = await _api.PostAsync(token, "/api/v1/invoices", new { cariId, direction = "Sales", kind = "Normal", invoiceNo = "A1", invoiceDate = "2026-12-01", lines = Array.Empty<object>() });
        noLines.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Hareketi_olan_cari_silinemez_409()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);
        await CreateInvoiceAsync(token, InvoiceBody(cariId));

        var delete = await _api.DeleteAsync(token, $"/api/v1/cariler/{cariId}");
        delete.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TestApi.ErrorCodeAsync(delete)).Should().Be("CARI_HAS_TRANSACTIONS");
    }

    [Fact]
    public async Task Not_ekleme_toplami_degistirmez_not_silinebilir()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);
        var id = (await CreateInvoiceAsync(token, InvoiceBody(cariId))).GetProperty("id").GetGuid();

        var add = await _api.PostAsync(token, $"/api/v1/invoices/{id}/notes", new { text = "  Ödeme 15 gün içinde yapılacak.  " });
        add.StatusCode.Should().Be(HttpStatusCode.Created);
        var note = await TestApi.ReadJsonAsync(add);
        note.GetProperty("text").GetString().Should().Be("Ödeme 15 gün içinde yapılacak.");
        note.GetProperty("authorName").GetString().Should().NotBeNullOrWhiteSpace();
        var noteId = note.GetProperty("id").GetGuid();
        noteId.Should().NotBeEmpty();

        var detail = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/invoices/{id}"));
        detail.GetProperty("grandTotal").GetDecimal().Should().Be(219.01m);
        detail.GetProperty("notes").GetArrayLength().Should().Be(1);
        (await TransactionsAsync(token, cariId)).Single().GetProperty("amount").GetDecimal().Should().Be(219.01m);

        (await _api.PostAsync(token, $"/api/v1/invoices/{id}/notes", new { text = " " })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _api.DeleteAsync(token, $"/api/v1/invoices/{id}/notes/{noteId}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var afterDelete = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/invoices/{id}"));
        afterDelete.GetProperty("notes").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task Liste_filtreleri_ve_resmi_pdf_gostergesi()
    {
        var token = await CompanyUserTokenAsync();
        var cariA = await CreateCariAsync(token, "Alfa", "1111111114");
        var cariB = await CreateCariAsync(token, "Beta", "4444444444");
        var sales = (await CreateInvoiceAsync(token, InvoiceBody(cariA, "Sales", "S-001"))).GetProperty("id").GetGuid();
        await CreateInvoiceAsync(token, InvoiceBody(cariB, "Purchase", "P-001"));
        await _api.PutFileAsync(token, $"/api/v1/invoices/{sales}/official-pdf", FakePdf(), "fatura.pdf");

        async Task<JsonElement[]> ListAsync(string query) =>
            [.. (await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/invoices{query}"))).GetProperty("items").EnumerateArray()];

        (await ListAsync("")).Should().HaveCount(2);
        var salesOnly = await ListAsync("?direction=Sales");
        salesOnly.Should().ContainSingle();
        salesOnly[0].GetProperty("hasOfficialPdf").GetBoolean().Should().BeTrue();
        salesOnly[0].GetProperty("cariTitle").GetString().Should().Be("Alfa");
        (await ListAsync($"?cariId={cariB}")).Single().GetProperty("hasOfficialPdf").GetBoolean().Should().BeFalse();
        (await ListAsync("?search=P-0")).Single().GetProperty("invoiceNo").GetString().Should().Be("P-001");
        (await ListAsync("?from=2026-12-02")).Should().BeEmpty();
        (await ListAsync("?from=2026-12-01&to=2026-12-01")).Should().HaveCount(2);
    }

    [Fact]
    public async Task Kiraci_izolasyonu_baska_sirketin_faturasi_404()
    {
        var tokenA = await CompanyUserTokenAsync("a@a.com", "1234567890");
        var tokenB = await CompanyUserTokenAsync("b@b.com", "10000000146");
        var cariA = await CreateCariAsync(tokenA);
        var cariB = await CreateCariAsync(tokenB);
        var invoiceA = (await CreateInvoiceAsync(tokenA, InvoiceBody(cariA))).GetProperty("id").GetGuid();

        (await _api.GetAsync(tokenB, $"/api/v1/invoices/{invoiceA}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.PutAsync(tokenB, $"/api/v1/invoices/{invoiceA}", InvoiceBody(cariB))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.DeleteAsync(tokenB, $"/api/v1/invoices/{invoiceA}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.PostAsync(tokenB, $"/api/v1/invoices/{invoiceA}/notes", new { text = "x" })).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.GetAsync(tokenB, $"/api/v1/cariler/{cariA}/transactions")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var listB = await TestApi.ReadJsonAsync(await _api.GetAsync(tokenB, "/api/v1/invoices"));
        listB.GetProperty("totalCount").GetInt32().Should().Be(0);

        // B, A'nın carisine fatura kesemez (cari bulunamadı → alan hatası, varlığı sızdırılmaz).
        var foreignCari = await _api.PostAsync(tokenB, "/api/v1/invoices", InvoiceBody(cariA));
        foreignCari.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ReadJsonAsync(foreignCari)).GetProperty("errors").TryGetProperty("cariId", out _).Should().BeTrue();

        // Aynı fatura no farklı şirketlerde serbest.
        await CreateInvoiceAsync(tokenB, InvoiceBody(cariB));
    }

    [Fact]
    public async Task Resmi_pdf_yuklenir_indirilir_degistirilir_silinir()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);
        var id = (await CreateInvoiceAsync(token, InvoiceBody(cariId))).GetProperty("id").GetGuid();
        var pdf = FakePdf();

        var upload = await _api.PutFileAsync(token, $"/api/v1/invoices/{id}/official-pdf", pdf, "../../etc/ABC 2026.pdf");
        upload.StatusCode.Should().Be(HttpStatusCode.OK, await upload.Content.ReadAsStringAsync(Ct));
        var info = await TestApi.ReadJsonAsync(upload);
        info.GetProperty("fileName").GetString().Should().Be("ABC 2026.pdf");
        info.GetProperty("size").GetInt64().Should().Be(pdf.Length);

        var download = await _api.GetAsync(token, $"/api/v1/invoices/{id}/official-pdf");
        download.StatusCode.Should().Be(HttpStatusCode.OK);
        download.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        download.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");
        (await download.Content.ReadAsByteArrayAsync(Ct)).Should().Equal(pdf);

        var inline = await _api.GetAsync(token, $"/api/v1/invoices/{id}/official-pdf?inline=true");
        inline.Content.Headers.ContentDisposition!.DispositionType.Should().Be("inline");

        var detail = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/invoices/{id}"));
        detail.GetProperty("officialPdf").GetProperty("fileName").GetString().Should().Be("ABC 2026.pdf");

        // Değiştir: eski dosya diskten ve kayıttan silinir.
        var replacement = FakePdf(4096);
        (await _api.PutFileAsync(token, $"/api/v1/invoices/{id}/official-pdf", replacement, "yeni.pdf")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await (await _api.GetAsync(token, $"/api/v1/invoices/{id}/official-pdf")).Content.ReadAsByteArrayAsync(Ct)).Should().Equal(replacement);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var paths = db.StoredFiles.IgnoreQueryFiltersForTest().Select(f => f.Path).ToList();
            paths.Should().ContainSingle();
            Directory.GetFiles(factory.StorageRoot, "*.pdf", SearchOption.AllDirectories)
                .Select(Path.GetFullPath)
                .Should().Contain(Path.GetFullPath(Path.Combine(factory.StorageRoot, paths[0])));
            paths[0].Should().Contain("/2026/resmi-faturalar/");
        }

        // Sil
        (await _api.DeleteAsync(token, $"/api/v1/invoices/{id}/official-pdf")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var gone = await _api.GetAsync(token, $"/api/v1/invoices/{id}/official-pdf");
        gone.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await TestApi.ErrorCodeAsync(gone)).Should().Be("OFFICIAL_PDF_NOT_FOUND");
    }

    [Fact]
    public async Task Pdf_olmayan_icerik_400_uzantisi_yanlis_400()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);
        var id = (await CreateInvoiceAsync(token, InvoiceBody(cariId))).GetProperty("id").GetGuid();

        var fake = await _api.PutFileAsync(token, $"/api/v1/invoices/{id}/official-pdf", Encoding.UTF8.GetBytes("<html>sahte</html>"), "fatura.pdf");
        fake.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ErrorCodeAsync(fake)).Should().Be("OFFICIAL_PDF_INVALID");

        var wrongExtension = await _api.PutFileAsync(token, $"/api/v1/invoices/{id}/official-pdf", FakePdf(), "fatura.exe");
        wrongExtension.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ErrorCodeAsync(wrongExtension)).Should().Be("OFFICIAL_PDF_INVALID");

        var detail = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/invoices/{id}"));
        detail.GetProperty("officialPdf").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task On_megabayt_ustu_413()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);
        var id = (await CreateInvoiceAsync(token, InvoiceBody(cariId))).GetProperty("id").GetGuid();

        var justOver = await _api.PutFileAsync(token, $"/api/v1/invoices/{id}/official-pdf", FakePdf(10 * 1024 * 1024 + 1), "buyuk.pdf");
        justOver.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        (await TestApi.ErrorCodeAsync(justOver)).Should().Be("OFFICIAL_PDF_TOO_LARGE");

        // Gövde sınırını da aşan istek Kestrel/form katmanında 413 olur.
        var huge = await _api.PutFileAsync(token, $"/api/v1/invoices/{id}/official-pdf", FakePdf(12 * 1024 * 1024), "dev.pdf");
        huge.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge, await huge.Content.ReadAsStringAsync(Ct));

        var exact = await _api.PutFileAsync(token, $"/api/v1/invoices/{id}/official-pdf", FakePdf(10 * 1024 * 1024), "tam.pdf");
        exact.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Baska_sirketin_faturasina_pdf_yukleme_ve_indirme_404()
    {
        var tokenA = await CompanyUserTokenAsync("a@a.com", "1234567890");
        var tokenB = await CompanyUserTokenAsync("b@b.com", "10000000146");
        var cariA = await CreateCariAsync(tokenA);
        var invoiceA = (await CreateInvoiceAsync(tokenA, InvoiceBody(cariA))).GetProperty("id").GetGuid();
        await _api.PutFileAsync(tokenA, $"/api/v1/invoices/{invoiceA}/official-pdf", FakePdf(), "a.pdf");

        (await _api.PutFileAsync(tokenB, $"/api/v1/invoices/{invoiceA}/official-pdf", FakePdf(), "b.pdf"))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.GetAsync(tokenB, $"/api/v1/invoices/{invoiceA}/official-pdf")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.DeleteAsync(tokenB, $"/api/v1/invoices/{invoiceA}/official-pdf")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // A'nın dosyası yerinde
        (await _api.GetAsync(tokenA, $"/api/v1/invoices/{invoiceA}/official-pdf")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Temizlik_jobi_resmi_pdfi_silmez_suresi_dolani_siler()
    {
        var token = await CompanyUserTokenAsync();
        var cariId = await CreateCariAsync(token);
        var id = (await CreateInvoiceAsync(token, InvoiceBody(cariId))).GetProperty("id").GetGuid();
        (await _api.PutFileAsync(token, $"/api/v1/invoices/{id}/official-pdf", FakePdf(), "resmi.pdf")).StatusCode.Should().Be(HttpStatusCode.OK);

        // Süresi dolmuş geçici dosya (ör. ekstre) ve süresi dolmamış olan.
        Guid expiredId, freshId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var companyId = db.StoredFiles.IgnoreQueryFiltersForTest().Select(f => f.CompanyId).First();
            StoredFile Temp(string name, DateTime expiresAt)
            {
                var path = $"{companyId}/2026/ekstreler/{name}";
                var full = Path.Combine(factory.StorageRoot, path);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, "gecici");
                return new StoredFile { Id = Guid.CreateVersion7(), CompanyId = companyId, Kind = StoredFileKind.Statement, Path = path,
                    FileName = name, ContentType = "application/pdf", Size = 6, ExpiresAt = expiresAt };
            }

            var expired = Temp("eski.pdf", DateTime.UtcNow.AddDays(-1));
            var fresh = Temp("yeni.pdf", DateTime.UtcNow.AddDays(1));
            expiredId = expired.Id;
            freshId = fresh.Id;
            db.StoredFiles.AddRange(expired, fresh);
            await db.SaveChangesAsync(Ct);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var deleted = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CleanupExpiredFilesCommand(), Ct);
            deleted.Should().Be(1);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var remaining = db.StoredFiles.IgnoreQueryFiltersForTest().Select(f => f.Id).ToList();
            remaining.Should().NotContain(expiredId).And.Contain(freshId).And.HaveCount(2);
        }

        Directory.GetFiles(factory.StorageRoot, "eski.pdf", SearchOption.AllDirectories).Should().BeEmpty();
        (await _api.GetAsync(token, $"/api/v1/invoices/{id}/official-pdf")).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

internal static class TestQueryExtensions
{
    /// <summary>Test doğrulaması: kiracı ve yumuşak silme filtreleri olmadan.</summary>
    public static IQueryable<T> IgnoreQueryFiltersForTest<T>(this IQueryable<T> query) where T : class =>
        Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.IgnoreQueryFilters(query);
}
