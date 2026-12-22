using System.Net;
using System.Text.Json;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests.Imports;

/// <summary>
/// Faz 8: e-Arşiv / e-Fatura XML önizlemesi (01-PROJE-TANIMI.md §10.1) ve XML'den fatura + yeni cari kaydı (K-075).
/// Örnekler tests/shared/einvoice altında.
/// </summary>
public sealed class InvoiceXmlImportTests(ApiFactory factory) : IAsyncLifetime
{
    private const string PreviewUrl = "/api/v1/imports/invoice-xml/preview";
    private readonly TestApi _api = new(factory);
    private Fixtures F => new(_api);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static byte[] Sample(string file) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestData", "einvoice", file));

    private Task<HttpResponseMessage> PreviewRawAsync(string token, byte[] content, string fileName = "fatura.xml") =>
        _api.PostFileAsync(token, PreviewUrl, content, fileName, "application/xml");

    private async Task<JsonElement> PreviewAsync(string token, string sample)
    {
        var response = await PreviewRawAsync(token, Sample(sample), sample);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return await TestApi.ReadJsonAsync(response);
    }

    private static string[] WarningCodes(JsonElement preview) =>
        preview.GetProperty("warnings").EnumerateArray().Select(w => w.GetProperty("code").GetString()!).ToArray();

    private async Task<int> CountAsync(string token, string url) =>
        (await TestApi.ReadJsonAsync(await _api.GetAsync(token, url))).GetProperty("totalCount").GetInt32();

    [Fact]
    public async Task Gercek_ornek_satis_olarak_forma_dokulur_ve_hicbir_sey_kaydedilmez()
    {
        // Örnekte satıcı şahıs işletmesi (TCKN 10000000146) = şirket.
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "10000000146", "Ayşe Yılmaz Makina");

        var preview = await PreviewAsync(token, "earsiv-satis-gercek.xml");

        preview.GetProperty("profileId").GetString().Should().Be("EARSIVFATURA");
        var draft = preview.GetProperty("draft");
        draft.GetProperty("direction").GetString().Should().Be("Sales");
        draft.GetProperty("kind").GetString().Should().Be("Normal");
        draft.GetProperty("invoiceNo").GetString().Should().Be("GIB2026000000001");
        draft.GetProperty("ettn").GetString().Should().Be("0f3b6a52-8d1e-4c7a-9b2e-5a4c3d2e1f00");
        draft.GetProperty("invoiceDate").GetString().Should().Be("2026-12-18");
        draft.GetProperty("cariId").ValueKind.Should().Be(JsonValueKind.Null);
        var newCari = draft.GetProperty("newCari");
        newCari.GetProperty("title").GetString().Should().Be("ÖRNEK PLASTİK AMBALAJ SANAYİ VE TİCARET LİMİTED ŞİRKETİ");
        newCari.GetProperty("taxNumber").GetString().Should().Be("9876543217");
        newCari.GetProperty("taxOffice").GetString().Should().Be("ÖRNEK VERGİ DAİRESİ");

        var lines = draft.GetProperty("lines").EnumerateArray().ToList();
        lines.Should().HaveCount(5);
        lines[1].GetProperty("description").GetString().Should().Be("Döner Kafa Tamiratı");
        lines[1].GetProperty("unitCode").GetString().Should().Be("C62");
        lines[1].GetProperty("unitPrice").GetDecimal().Should().Be(20000);
        lines[1].GetProperty("vatRate").GetInt32().Should().Be(20);
        lines[1].GetProperty("discountType").GetString().Should().Be("None");

        // Hesaplanan toplamlar XML ile birebir.
        var xml = preview.GetProperty("xmlTotals");
        var calculated = preview.GetProperty("calculatedTotals");
        foreach (var field in new[] { "netTotal", "vatTotal", "grandTotal", "payableTotal" })
            calculated.GetProperty(field).GetDecimal().Should().Be(xml.GetProperty(field).GetDecimal(), field);
        calculated.GetProperty("payableTotal").GetDecimal().Should().Be(34080);

        WarningCodes(preview).Should().Equal("CARI_NOT_FOUND");
        preview.GetProperty("notes").EnumerateArray().Select(n => n.GetString()).Should().Contain("Ödeme Koşulu Vade 30 Gün");

        // Önizleme kayıt yapmaz; yüklenen dosya (30 gün) indirilebilir.
        (await CountAsync(token, "/api/v1/invoices")).Should().Be(0);
        (await CountAsync(token, "/api/v1/cariler")).Should().Be(0);
        var file = await _api.GetAsync(token, $"/api/v1/files/{preview.GetProperty("fileId").GetGuid()}");
        file.StatusCode.Should().Be(HttpStatusCode.OK);
        (await file.Content.ReadAsByteArrayAsync(Ct)).Should().Equal(Sample("earsiv-satis-gercek.xml"));
    }

    [Fact]
    public async Task Alis_faturasi_cari_eslesir_iskontolar_ve_birimler_aktarilir()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1111111114", "Test Şirketi Ltd. Şti.");
        var cari = await F.CariAsync(token, "Tedarik Yapı", "9876543217");

        var preview = await PreviewAsync(token, "efatura-alis-coklu-kdv-iskonto.xml");
        var draft = preview.GetProperty("draft");

        draft.GetProperty("direction").GetString().Should().Be("Purchase");
        draft.GetProperty("cariId").GetGuid().Should().Be(cari);
        draft.GetProperty("cariTitle").GetString().Should().Be("Tedarik Yapı");
        draft.GetProperty("newCari").ValueKind.Should().Be(JsonValueKind.Null);
        draft.GetProperty("dueDate").GetString().Should().Be("2027-01-09");

        var lines = draft.GetProperty("lines").EnumerateArray().ToList();
        lines.Select(l => l.GetProperty("vatRate").GetInt32()).Should().Equal(20, 1, 10);
        lines[0].GetProperty("unitCode").GetString().Should().Be("KGM");
        lines[0].GetProperty("discountType").GetString().Should().Be("Rate");
        lines[0].GetProperty("discountValue").GetDecimal().Should().Be(10);
        lines[2].GetProperty("discountType").GetString().Should().Be("Amount");
        lines[2].GetProperty("discountValue").GetDecimal().Should().Be(50);
        lines[2].GetProperty("unitCode").ValueKind.Should().Be(JsonValueKind.Null);
        lines[2].GetProperty("unitName").GetString().Should().Be("NIU");

        WarningCodes(preview).Should().Equal("UNKNOWN_UNIT");
        preview.GetProperty("calculatedTotals").GetProperty("payableTotal").GetDecimal().Should().Be(1612.88m);
        preview.GetProperty("calculatedTotals").GetProperty("vatTotal").GetDecimal().Should().Be(225.38m);
    }

    [Fact]
    public async Task Tevkifatli_satis_onda_bir_oranla_gelir()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1111111114", "Test Şirketi Ltd. Şti.");
        var preview = await PreviewAsync(token, "earsiv-satis-tevkifat.xml");

        preview.GetProperty("draft").GetProperty("direction").GetString().Should().Be("Sales");
        preview.GetProperty("draft").GetProperty("withholdingTenths").GetInt32().Should().Be(5);
        var calculated = preview.GetProperty("calculatedTotals");
        calculated.GetProperty("withholdingAmount").GetDecimal().Should().Be(1000);
        calculated.GetProperty("payableTotal").GetDecimal().Should().Be(11000);
        WarningCodes(preview).Should().NotContain("TOTAL_MISMATCH");
    }

    [Fact]
    public async Task Musterinin_kestigi_iade_faturasi_satis_iadesidir_sahis_cari_onerilir()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1111111114", "Test Şirketi Ltd. Şti.");
        var draft = (await PreviewAsync(token, "earsiv-iade-sahis.xml")).GetProperty("draft");

        draft.GetProperty("direction").GetString().Should().Be("Sales");
        draft.GetProperty("kind").GetString().Should().Be("Return");
        draft.GetProperty("newCari").GetProperty("title").GetString().Should().Be("Ali Veli");
        draft.GetProperty("newCari").GetProperty("taxNumber").GetString().Should().Be("10000000146");
    }

    [Fact]
    public async Task XMLden_fatura_ve_yeni_cari_tek_islemde_kaydedilir_ikinci_yuklemede_ETTN_uyarisi()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "10000000146", "Ayşe Yılmaz Makina");
        var draft = (await PreviewAsync(token, "earsiv-satis-gercek.xml")).GetProperty("draft");

        var create = await _api.PostAsync(token, "/api/v1/invoices", InvoiceBody(draft));
        create.StatusCode.Should().Be(HttpStatusCode.Created, await create.Content.ReadAsStringAsync(Ct));
        var invoice = await TestApi.ReadJsonAsync(create);
        invoice.GetProperty("source").GetString().Should().Be("Xml");
        invoice.GetProperty("payableTotal").GetDecimal().Should().Be(34080);
        invoice.GetProperty("ettn").GetString().Should().Be("0f3b6a52-8d1e-4c7a-9b2e-5a4c3d2e1f00");

        var cariId = invoice.GetProperty("cariId").GetGuid();
        var cari = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{cariId}"));
        cari.GetProperty("taxNumber").GetString().Should().Be("9876543217");
        var balance = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{cariId}/balance"));
        balance.GetProperty("balance").GetDecimal().Should().Be(34080);

        var again = await PreviewAsync(token, "earsiv-satis-gercek.xml");
        WarningCodes(again).Should().BeEquivalentTo(["ETTN_EXISTS", "INVOICE_NO_EXISTS"]);
        again.GetProperty("draft").GetProperty("cariId").GetGuid().Should().Be(cariId);

        // Aynı faturayı ikinci kez kaydetmek reddedilir; bu arada ikinci bir cari de açılmaz.
        var duplicate = await _api.PostAsync(token, "/api/v1/invoices", InvoiceBody(draft));
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await CountAsync(token, "/api/v1/cariler")).Should().Be(1);
    }

    [Fact]
    public async Task Yeni_cari_vergi_numarasi_zaten_varsa_ne_cari_ne_fatura_olusur()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "10000000146", "Ayşe Yılmaz Makina");
        var draft = (await PreviewAsync(token, "earsiv-satis-gercek.xml")).GetProperty("draft");
        await F.CariAsync(token, "Aynı Vergi No", "9876543217");

        var response = await _api.PostAsync(token, "/api/v1/invoices", InvoiceBody(draft));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TestApi.ErrorCodeAsync(response)).Should().Be("CARI_TAX_NUMBER_EXISTS");
        (await CountAsync(token, "/api/v1/invoices")).Should().Be(0);
        (await CountAsync(token, "/api/v1/cariler")).Should().Be(1);
    }

    [Fact]
    public async Task Yeni_cari_alanlari_dogrulanir()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "10000000146", "Ayşe Yılmaz Makina");
        var draft = (await PreviewAsync(token, "earsiv-satis-gercek.xml")).GetProperty("draft");
        var body = InvoiceBody(draft);
        body["newCari"] = new { title = "", taxNumber = "123" };

        var response = await _api.PostAsync(token, "/api/v1/invoices", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await TestApi.ReadJsonAsync(response)).GetProperty("errors");
        errors.TryGetProperty("newCari.title", out _).Should().BeTrue();
        errors.TryGetProperty("newCari.taxNumber", out _).Should().BeTrue();
    }

    [Fact]
    public async Task TRY_disi_fatura_reddedilir()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1111111114", "Test Şirketi Ltd. Şti.");
        var response = await PreviewRawAsync(token, Sample("efatura-dovizli-usd.xml"));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await TestApi.ErrorCodeAsync(response)).Should().Be("INVOICE_XML_CURRENCY");
        (await response.Content.ReadAsStringAsync(Ct)).Should().Contain("Sadece TL faturalar desteklenir");
    }

    [Fact]
    public async Task Sirkete_ait_olmayan_fatura_reddedilir()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Başka Şirket");
        var response = await PreviewRawAsync(token, Sample("efatura-alis-coklu-kdv-iskonto.xml"));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await TestApi.ErrorCodeAsync(response)).Should().Be("INVOICE_XML_NOT_OURS");
    }

    [Theory]
    [InlineData("bozuk.xml", "fatura.xml", "INVOICE_XML_INVALID")]
    [InlineData("xxe-dtd.xml", "fatura.xml", "INVOICE_XML_UNSAFE")]
    [InlineData("earsiv-satis-gercek.xml", "fatura.pdf", "INVOICE_XML_INVALID")]
    public async Task Gecersiz_dosyalar_400(string sample, string fileName, string errorCode)
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "10000000146", "Ayşe Yılmaz Makina");
        var response = await PreviewRawAsync(token, Sample(sample), fileName);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ErrorCodeAsync(response)).Should().Be(errorCode);
    }

    [Fact]
    public async Task Bes_MBtan_buyuk_dosya_413()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "10000000146", "Ayşe Yılmaz Makina");
        var big = new byte[5 * 1024 * 1024 + 1];
        var response = await PreviewRawAsync(token, big);

        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        (await TestApi.ErrorCodeAsync(response)).Should().Be("INVOICE_XML_TOO_LARGE");
    }

    [Fact]
    public async Task SystemAdmin_kullanamaz()
    {
        var admin = await _api.LoginAdminAsync();
        var response = await PreviewRawAsync(admin.AccessToken, Sample("earsiv-satis-gercek.xml"));
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>İstemcinin yaptığı gibi: önizleme taslağı + source=Xml.</summary>
    private static Dictionary<string, object?> InvoiceBody(JsonElement draft)
    {
        var body = JsonSerializer.Deserialize<Dictionary<string, object?>>(draft.GetRawText())!;
        body["source"] = "Xml";
        if (draft.GetProperty("cariId").ValueKind == JsonValueKind.Null) body["cariId"] = Guid.Empty;
        body.Remove("cariTitle");
        return body;
    }
}
