using System.Net;
using System.Text.Json;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// Diğer cari hareketler ve bakiye (Faz 4): tahsilat, ödeme, çek, senet, dekont; tarih itibarıyla bakiye,
/// yürüyen bakiye sırası, faturaya bağlı hareketin korunması, kiracı izolasyonu.
/// </summary>
public sealed class CariTransactionTests(ApiFactory factory) : IAsyncLifetime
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

    /// <summary>KDV'siz tek kalemli fatura: ödenecek tutar = <paramref name="amount"/>.</summary>
    private async Task<Guid> CreateInvoiceAsync(string token, Guid cariId, string direction, decimal amount, string date, string invoiceNo)
    {
        var response = await _api.PostAsync(token, "/api/v1/invoices", new
        {
            cariId, direction, kind = "Normal", invoiceNo, invoiceDate = date,
            lines = new[] { new { description = "Mal", quantity = 1, unitCode = "C62", unitPrice = amount, discountType = "None", discountValue = 0, vatRate = 0 } },
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return (await TestApi.ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    private static object Body(Guid cariId, string type, decimal amount, string date = "2026-12-05", string? paymentMethod = null,
        object? instrument = null, string? dueDate = null, string? documentNo = null, string? description = null) =>
        new { cariId, type, date, dueDate, documentNo, description, amount, paymentMethod, instrument };

    private async Task<JsonElement> CreateAsync(string token, object body)
    {
        var response = await _api.PostAsync(token, "/api/v1/transactions", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return await TestApi.ReadJsonAsync(response);
    }

    private async Task<JsonElement> BalanceAsync(string token, Guid cariId, string? asOf = null)
    {
        var url = $"/api/v1/cariler/{cariId}/balance" + (asOf is null ? "" : $"?asOf={asOf}");
        var response = await _api.GetAsync(token, url);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return await TestApi.ReadJsonAsync(response);
    }

    private async Task<JsonElement> ListAsync(string token, Guid cariId, string query = "")
    {
        var response = await _api.GetAsync(token, $"/api/v1/cariler/{cariId}/transactions{query}");
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return await TestApi.ReadJsonAsync(response);
    }

    private static object Cheque(string number = "CEK-001", string? bank = "Ziraat Bankası", string? party = "Ali Veli") =>
        new { number, bankName = bank, branchName = "Kadıköy", partyName = party };

    [Fact]
    public async Task Senaryo_satis_1000_tahsilat_400_cek_300_bakiye_300_B_ve_alis_500_odeme_500_sifir()
    {
        var token = await CompanyUserTokenAsync();
        var musteri = await CreateCariAsync(token);
        var tedarikci = await CreateCariAsync(token, "Ege Tedarik A.Ş.", "2222222224");

        await CreateInvoiceAsync(token, musteri, "Sales", 1000m, "2026-12-01", "SAT2026000000001");
        await CreateAsync(token, Body(musteri, "Collection", 400m, paymentMethod: "Cash"));
        await CreateAsync(token, Body(musteri, "ReceivedCheque", 300m, instrument: Cheque(), dueDate: "2027-02-28"));

        var b1 = await BalanceAsync(token, musteri);
        b1.GetProperty("debitTotal").GetDecimal().Should().Be(1000m);
        b1.GetProperty("creditTotal").GetDecimal().Should().Be(700m);
        b1.GetProperty("balance").GetDecimal().Should().Be(300m, "pozitif bakiye = B (cari borçlu)");

        await CreateInvoiceAsync(token, tedarikci, "Purchase", 500m, "2026-12-02", "ALS2026000000001");
        await CreateAsync(token, Body(tedarikci, "Payment", 500m, paymentMethod: "BankTransfer"));
        (await BalanceAsync(token, tedarikci)).GetProperty("balance").GetDecimal().Should().Be(0m);
    }

    [Fact]
    public async Task Tum_hareket_turleri_girilince_bakiye_elle_hesaplananla_ayni()
    {
        var token = await CompanyUserTokenAsync();
        var cari = await CreateCariAsync(token);

        await CreateInvoiceAsync(token, cari, "Sales", 5000m, "2026-12-01", "SAT2026000000001");          // +5000
        await CreateAsync(token, Body(cari, "Collection", 1000m, paymentMethod: "CreditCard"));               // −1000
        await CreateAsync(token, Body(cari, "Payment", 250.50m, paymentMethod: "Cash"));                     // +250,50
        await CreateAsync(token, Body(cari, "ReceivedCheque", 700m, instrument: Cheque(), dueDate: "2027-01-31")); // −700
        await CreateAsync(token, Body(cari, "IssuedCheque", 300m, instrument: Cheque("FC-9", "Akbank", null), dueDate: "2027-01-15")); // +300
        await CreateAsync(token, Body(cari, "ReceivedNote", 400m, instrument: new { number = "SN-1", partyName = "Ali Veli" }, dueDate: "2027-03-01")); // −400
        await CreateAsync(token, Body(cari, "IssuedNote", 150m, instrument: new { number = "SN-2" }, dueDate: "2027-03-15"));   // +150
        await CreateAsync(token, Body(cari, "DebitNote", 75.25m, description: "Vade farkı"));               // +75,25
        await CreateAsync(token, Body(cari, "CreditNote", 25.75m, description: "Fiyat farkı"));             // −25,75

        var expected = 5000m - 1000m + 250.50m - 700m + 300m - 400m + 150m + 75.25m - 25.75m;
        var balance = await BalanceAsync(token, cari);
        balance.GetProperty("balance").GetDecimal().Should().Be(expected);
        balance.GetProperty("debitTotal").GetDecimal().Should().Be(5000m + 250.50m + 300m + 150m + 75.25m);

        var list = await ListAsync(token, cari, "?pageSize=100");
        var items = list.GetProperty("items").EnumerateArray().ToArray();
        items.Should().HaveCount(9);
        items.Last().GetProperty("balance").GetDecimal().Should().Be(expected);
    }

    [Fact]
    public async Task Tarih_itibariyla_bakiye_o_gun_dahil()
    {
        var token = await CompanyUserTokenAsync();
        var cari = await CreateCariAsync(token);
        await CreateInvoiceAsync(token, cari, "Sales", 1000m, "2026-11-10", "SAT2026000000001");
        await CreateAsync(token, Body(cari, "Collection", 300m, "2026-11-20", "Cash"));
        await CreateAsync(token, Body(cari, "Collection", 200m, "2026-12-10", "Cash"));

        (await BalanceAsync(token, cari, "2026-11-09")).GetProperty("balance").GetDecimal().Should().Be(0m);
        (await BalanceAsync(token, cari, "2026-11-10")).GetProperty("balance").GetDecimal().Should().Be(1000m);
        (await BalanceAsync(token, cari, "2026-11-30")).GetProperty("balance").GetDecimal().Should().Be(700m);
        (await BalanceAsync(token, cari)).GetProperty("balance").GetDecimal().Should().Be(500m);
    }

    [Fact]
    public async Task Yuruyen_bakiye_tarih_sonra_giris_sirasiyla_ve_sayfalar_arasinda_dogru()
    {
        var token = await CompanyUserTokenAsync();
        var cari = await CreateCariAsync(token);
        // Giriş sırası tarih sırasından farklı: sıra tarih, aynı günde oluşturulma sırası olmalı.
        await CreateAsync(token, Body(cari, "DebitNote", 100m, "2026-12-03", documentNo: "D3"));
        await CreateAsync(token, Body(cari, "DebitNote", 10m, "2026-12-01", documentNo: "D1a"));
        await CreateAsync(token, Body(cari, "CreditNote", 4m, "2026-12-01", documentNo: "D1b"));
        await CreateAsync(token, Body(cari, "DebitNote", 1000m, "2026-12-02", documentNo: "D2"));
        await CreateAsync(token, Body(cari, "CreditNote", 6m, "2026-12-01", documentNo: "D1c"));

        string[] order = ["D1a", "D1b", "D1c", "D2", "D3"];
        decimal[] balances = [10m, 6m, 0m, 1000m, 1100m];

        var all = (await ListAsync(token, cari)).GetProperty("items").EnumerateArray().ToArray();
        all.Select(i => i.GetProperty("documentNo").GetString()).Should().Equal(order);
        all.Select(i => i.GetProperty("balance").GetDecimal()).Should().Equal(balances);

        // 2'şerli sayfalar: ikinci sayfa öncekileri hesaba katar.
        var page2 = (await ListAsync(token, cari, "?page=2&pageSize=2")).GetProperty("items").EnumerateArray().ToArray();
        page2.Select(i => i.GetProperty("documentNo").GetString()).Should().Equal("D1c", "D2");
        page2.Select(i => i.GetProperty("balance").GetDecimal()).Should().Equal(0m, 1000m);

        // Azalan sıra: aynı satırlar aynı bakiyeyle, en yeni üstte.
        var desc = (await ListAsync(token, cari, "?descending=true&page=1&pageSize=2")).GetProperty("items").EnumerateArray().ToArray();
        desc.Select(i => i.GetProperty("documentNo").GetString()).Should().Equal("D3", "D2");
        desc.Select(i => i.GetProperty("balance").GetDecimal()).Should().Equal(1100m, 1000m);
        var descPage2 = (await ListAsync(token, cari, "?descending=true&page=2&pageSize=2")).GetProperty("items").EnumerateArray().ToArray();
        descPage2.Select(i => i.GetProperty("documentNo").GetString()).Should().Equal("D1c", "D1b");
        descPage2.Select(i => i.GetProperty("balance").GetDecimal()).Should().Equal(0m, 6m);
    }

    [Fact]
    public async Task Cek_bilgisi_kaydedilir_guncellenir_ve_ture_gore_temizlenir()
    {
        var token = await CompanyUserTokenAsync();
        var cari = await CreateCariAsync(token);
        var created = await CreateAsync(token, Body(cari, "ReceivedCheque", 300m, instrument: Cheque(), dueDate: "2027-02-28", documentNo: " CK1 "));
        var id = created.GetProperty("id").GetGuid();
        created.GetProperty("debitCredit").GetString().Should().Be("Credit");
        created.GetProperty("documentNo").GetString().Should().Be("CK1");
        created.GetProperty("instrument").GetProperty("bankName").GetString().Should().Be("Ziraat Bankası");
        created.GetProperty("instrument").GetProperty("partyName").GetString().Should().Be("Ali Veli");
        created.GetProperty("sourceType").GetString().Should().Be("Manual");

        var update = await _api.PutAsync(token, $"/api/v1/transactions/{id}",
            Body(cari, "ReceivedCheque", 350m, instrument: Cheque("CEK-002", "Garanti BBVA"), dueDate: "2027-03-31"));
        update.StatusCode.Should().Be(HttpStatusCode.OK, await update.Content.ReadAsStringAsync(Ct));
        var fetched = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/transactions/{id}"));
        fetched.GetProperty("amount").GetDecimal().Should().Be(350m);
        fetched.GetProperty("instrument").GetProperty("number").GetString().Should().Be("CEK-002");
        fetched.GetProperty("instrument").GetProperty("bankName").GetString().Should().Be("Garanti BBVA");

        // Tür dekonta çevrilince çek bilgisi ve ödeme şekli tutulmaz.
        var toDekont = await _api.PutAsync(token, $"/api/v1/transactions/{id}",
            Body(cari, "DebitNote", 50m, paymentMethod: "Cash", instrument: Cheque()));
        toDekont.StatusCode.Should().Be(HttpStatusCode.OK);
        var dekont = await TestApi.ReadJsonAsync(toDekont);
        dekont.GetProperty("debitCredit").GetString().Should().Be("Debit");
        dekont.GetProperty("instrument").ValueKind.Should().Be(JsonValueKind.Null);
        dekont.GetProperty("paymentMethod").ValueKind.Should().Be(JsonValueKind.Null);
        (await BalanceAsync(token, cari)).GetProperty("balance").GetDecimal().Should().Be(50m);
    }

    [Theory]
    [InlineData("Collection", null, null, null, "paymentMethod")]
    [InlineData("ReceivedCheque", null, null, "2027-01-01", "instrument")]
    [InlineData("ReceivedCheque", null, "{\"number\":\"C1\"}", "2027-01-01", "instrument.bankName")]
    [InlineData("IssuedNote", null, "{\"number\":\"\"}", "2027-01-01", "instrument.number")]
    [InlineData("ReceivedNote", null, "{\"number\":\"S1\"}", null, "dueDate")]
    [InlineData("SalesInvoice", null, null, null, "type")]
    public async Task Ture_ozel_alan_dogrulamasi(string type, string? paymentMethod, string? instrumentJson, string? dueDate, string field)
    {
        var token = await CompanyUserTokenAsync();
        var cari = await CreateCariAsync(token);
        JsonElement? instrument = instrumentJson is null ? null : JsonSerializer.Deserialize<JsonElement>(instrumentJson);
        var response = await _api.PostAsync(token, "/api/v1/transactions",
            new { cariId = cari, type, date = "2026-12-05", dueDate, amount = 10m, paymentMethod, instrument });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ReadJsonAsync(response)).GetProperty("errors").TryGetProperty(field, out _).Should().BeTrue(field);
    }

    [Theory]
    [InlineData(0, "amount")]
    [InlineData(-5, "amount")]
    [InlineData(10.555, "amount")]
    public async Task Tutar_pozitif_ve_en_fazla_iki_hane(decimal amount, string field)
    {
        var token = await CompanyUserTokenAsync();
        var cari = await CreateCariAsync(token);
        var response = await _api.PostAsync(token, "/api/v1/transactions", Body(cari, "DebitNote", amount));
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ReadJsonAsync(response)).GetProperty("errors").TryGetProperty(field, out _).Should().BeTrue();
    }

    [Fact]
    public async Task Vade_tarihi_hareket_tarihinden_once_olamaz()
    {
        var token = await CompanyUserTokenAsync();
        var cari = await CreateCariAsync(token);
        var response = await _api.PostAsync(token, "/api/v1/transactions",
            Body(cari, "ReceivedCheque", 10m, "2026-12-05", instrument: Cheque(), dueDate: "2026-12-04"));
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ReadJsonAsync(response)).GetProperty("errors").TryGetProperty("dueDate", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Faturaya_bagli_hareket_bu_uctan_degistirilemez_ve_silinemez()
    {
        var token = await CompanyUserTokenAsync();
        var cari = await CreateCariAsync(token);
        await CreateInvoiceAsync(token, cari, "Sales", 1000m, "2026-12-01", "SAT2026000000001");
        var invoiceTx = (await ListAsync(token, cari)).GetProperty("items")[0];
        invoiceTx.GetProperty("sourceType").GetString().Should().Be("Invoice");
        var id = invoiceTx.GetProperty("id").GetGuid();

        var put = await _api.PutAsync(token, $"/api/v1/transactions/{id}", Body(cari, "DebitNote", 1m));
        put.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TestApi.ErrorCodeAsync(put)).Should().Be("TRANSACTION_MANAGED_BY_INVOICE");

        var delete = await _api.DeleteAsync(token, $"/api/v1/transactions/{id}");
        delete.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await BalanceAsync(token, cari)).GetProperty("balance").GetDecimal().Should().Be(1000m);
    }

    [Fact]
    public async Task Silinen_hareket_bakiyeye_girmez_ve_bulunamaz()
    {
        var token = await CompanyUserTokenAsync();
        var cari = await CreateCariAsync(token);
        await CreateAsync(token, Body(cari, "DebitNote", 100m));
        var credit = await CreateAsync(token, Body(cari, "CreditNote", 40m));
        var id = credit.GetProperty("id").GetGuid();

        (await _api.DeleteAsync(token, $"/api/v1/transactions/{id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await BalanceAsync(token, cari)).GetProperty("balance").GetDecimal().Should().Be(100m);
        (await ListAsync(token, cari)).GetProperty("totalCount").GetInt32().Should().Be(1);
        (await _api.GetAsync(token, $"/api/v1/transactions/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Hareketi_olan_cari_silinemez()
    {
        var token = await CompanyUserTokenAsync();
        var cari = await CreateCariAsync(token);
        await CreateAsync(token, Body(cari, "Collection", 10m, paymentMethod: "Cash"));
        var response = await _api.DeleteAsync(token, $"/api/v1/cariler/{cari}");
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TestApi.ErrorCodeAsync(response)).Should().Be("CARI_HAS_TRANSACTIONS");
    }

    [Fact]
    public async Task Kiraci_izolasyonu_baska_sirketin_hareketi_ve_carisi_gorunmez()
    {
        var tokenA = await CompanyUserTokenAsync("ayse@a.com", "1234567890");
        var cariA = await CreateCariAsync(tokenA);
        var txA = (await CreateAsync(tokenA, Body(cariA, "Collection", 400m, paymentMethod: "Cash"))).GetProperty("id").GetGuid();

        var tokenB = await CompanyUserTokenAsync("mehmet@b.com", "3333333339");
        (await _api.GetAsync(tokenB, $"/api/v1/transactions/{txA}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.PutAsync(tokenB, $"/api/v1/transactions/{txA}", Body(cariA, "DebitNote", 1m))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.DeleteAsync(tokenB, $"/api/v1/transactions/{txA}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.GetAsync(tokenB, $"/api/v1/cariler/{cariA}/balance")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.GetAsync(tokenB, $"/api/v1/cariler/{cariA}/transactions")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // B, A'nın carisine hareket yazamaz.
        var create = await _api.PostAsync(tokenB, "/api/v1/transactions", Body(cariA, "DebitNote", 1m));
        create.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ReadJsonAsync(create)).GetProperty("errors").TryGetProperty("cariId", out _).Should().BeTrue();

        (await BalanceAsync(tokenA, cariA)).GetProperty("balance").GetDecimal().Should().Be(-400m);
    }
}
