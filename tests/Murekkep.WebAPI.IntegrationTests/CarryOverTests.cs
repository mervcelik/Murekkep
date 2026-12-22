using System.Net;
using System.Text.Json;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// Dönem sonu devir (Faz 5, K-036/K-037/K-065/K-066): hesaplama, idempotentlik, "güncel değil" işareti ve yeniden
/// hesaplama, zincir, elle devir ve onaysız ezilmemesi, eşzamanlılık, hatırlatma, kiracı izolasyonu.
/// </summary>
public sealed class CarryOverTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<string> TokenAsync(string email = "ayse@firma.com", string companyTaxNumber = "1234567890")
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken, $"Şirket {email}", companyTaxNumber);
        var (_, session) = await _api.CreateReadyUserAsync(admin.AccessToken, companyId, email);
        return session.AccessToken;
    }

    private async Task<Guid> CariAsync(string token, string title, string taxNumber)
    {
        var response = await _api.PostAsync(token, "/api/v1/cariler", new { title, taxNumber });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await TestApi.ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    /// <summary>Borç dekontu (+) veya alacak dekontu (−) ile belirli tarihte hareket.</summary>
    private async Task<Guid> TxAsync(string token, Guid cariId, decimal signedAmount, string date)
    {
        var response = await _api.PostAsync(token, "/api/v1/transactions", new
        {
            cariId,
            type = signedAmount >= 0 ? "DebitNote" : "CreditNote",
            date,
            amount = Math.Abs(signedAmount),
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return (await TestApi.ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> RunAsync(string token, int year, bool overwriteManual = false)
    {
        var response = await _api.PostAsync(token, $"/api/v1/carry-overs/{year}/run", new { overwriteManual });
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return await TestApi.ReadJsonAsync(response);
    }

    private async Task<JsonElement[]> ListAsync(string token, int year)
    {
        var response = await _api.GetAsync(token, $"/api/v1/carry-overs?year={year}&pageSize=100");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return [.. (await TestApi.ReadJsonAsync(response)).GetProperty("items").EnumerateArray()];
    }

    private async Task<JsonElement> StatusAsync(string token, int year)
    {
        var response = await _api.GetAsync(token, $"/api/v1/carry-overs/status?year={year}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await TestApi.ReadJsonAsync(response);
    }

    private static JsonElement For(JsonElement[] items, Guid cariId) =>
        items.Single(i => i.GetProperty("cariId").GetGuid() == cariId);

    private static (decimal Amount, string Dc, string Source, bool Stale) Read(JsonElement item) => (
        item.GetProperty("amount").GetDecimal(),
        item.GetProperty("debitCredit").GetString()!,
        item.GetProperty("source").GetString()!,
        item.GetProperty("isStale").GetBoolean());

    [Fact]
    public async Task Yil_hareketlerinden_devir_dogru_tutar_ve_yonde_sifir_bakiyeye_kayit_yok()
    {
        var token = await TokenAsync();
        var borclu = await CariAsync(token, "Borçlu A.Ş.", "1111111114");
        var alacakli = await CariAsync(token, "Alacaklı Ltd.", "2222222224");
        var sifir = await CariAsync(token, "Sıfır Ltd.", "3333333339");

        await TxAsync(token, borclu, 1000m, "2026-03-01");
        await TxAsync(token, borclu, -400m, "2026-12-31");
        await TxAsync(token, borclu, 999m, "2027-01-01");   // devir yılına ait, devre girmez
        await TxAsync(token, alacakli, -250.75m, "2026-06-15");
        await TxAsync(token, sifir, 100m, "2026-02-01");
        await TxAsync(token, sifir, -100m, "2026-02-02");

        var result = await RunAsync(token, 2027);
        result.GetProperty("created").GetInt32().Should().Be(2);

        var items = await ListAsync(token, 2027);
        items.Should().HaveCount(2, "sıfır bakiyeli cariye devir yazılmaz (K-066)");
        Read(For(items, borclu)).Should().Be((600m, "Debit", "Calculated", false));
        Read(For(items, alacakli)).Should().Be((250.75m, "Credit", "Calculated", false));

        // Hesaplanan devir bakiyeyi değiştirmez (zaten önceki hareketlerin toplamı).
        var balance = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{borclu}/balance"));
        balance.GetProperty("balance").GetDecimal().Should().Be(1599m);
    }

    [Fact]
    public async Task Iki_kez_calistirma_tek_kayit_uretir()
    {
        var token = await TokenAsync();
        var cari = await CariAsync(token, "Deniz Gıda", "1111111114");
        await TxAsync(token, cari, 500m, "2026-05-05");

        await RunAsync(token, 2027);
        var second = await RunAsync(token, 2027);
        second.GetProperty("created").GetInt32().Should().Be(0);
        second.GetProperty("updated").GetInt32().Should().Be(0);
        (await ListAsync(token, 2027)).Should().ContainSingle();
    }

    [Fact]
    public async Task Eszamanli_iki_devir_istegi_cift_kayit_uretmez()
    {
        var token = await TokenAsync();
        var a = await CariAsync(token, "A Ltd.", "1111111114");
        var b = await CariAsync(token, "B Ltd.", "2222222224");
        await TxAsync(token, a, 100m, "2026-01-10");
        await TxAsync(token, b, -200m, "2026-01-11");

        var responses = await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => _api.PostAsync(token, "/api/v1/carry-overs/2027/run", new { overwriteManual = false })));
        responses.Should().AllSatisfy(r => r.StatusCode.Should().Be(HttpStatusCode.OK));
        (await ListAsync(token, 2027)).Should().HaveCount(2);
        (await StatusAsync(token, 2027)).GetProperty("isDone").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Devirden_sonra_onceki_yila_hareket_guncel_degil_yapar_yeniden_hesapla_duzeltir()
    {
        var token = await TokenAsync();
        var cari = await CariAsync(token, "Deniz Gıda", "1111111114");
        var bos = await CariAsync(token, "Boş Ltd.", "2222222224");
        await TxAsync(token, cari, 1000m, "2026-04-01");
        await RunAsync(token, 2027);

        // Aynı yıla (2027) hareket devri etkilemez.
        await TxAsync(token, cari, 50m, "2027-02-01");
        (await StatusAsync(token, 2027)).GetProperty("isStale").GetBoolean().Should().BeFalse();

        // 2026'ya hareket: carinin devri ve yılın devri güncel değil.
        var late = await TxAsync(token, cari, -300m, "2026-12-20");
        Read(For(await ListAsync(token, 2027), cari)).Stale.Should().BeTrue();
        var status = await StatusAsync(token, 2027);
        status.GetProperty("isStale").GetBoolean().Should().BeTrue();
        status.GetProperty("staleYears").EnumerateArray().Select(y => y.GetInt32()).Should().Equal(2027);

        // Devri olmayan (sıfır bakiyeli) cariye eski tarihli hareket: yılın devri yine güncel değil olur.
        await RunAsync(token, 2027);
        (await StatusAsync(token, 2027)).GetProperty("isStale").GetBoolean().Should().BeFalse();
        await TxAsync(token, bos, 80m, "2026-11-11");
        (await StatusAsync(token, 2027)).GetProperty("isStale").GetBoolean().Should().BeTrue();

        await RunAsync(token, 2027);
        var items = await ListAsync(token, 2027);
        Read(For(items, cari)).Should().Be((700m, "Debit", "Calculated", false));
        Read(For(items, bos)).Should().Be((80m, "Debit", "Calculated", false));
        (await StatusAsync(token, 2027)).GetProperty("isStale").GetBoolean().Should().BeFalse();

        // Eski yıldaki hareket silinir ya da tarihi taşınırsa da işaretlenir.
        (await _api.DeleteAsync(token, $"/api/v1/transactions/{late}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        Read(For(await ListAsync(token, 2027), cari)).Stale.Should().BeTrue();
        await RunAsync(token, 2027);
        Read(For(await ListAsync(token, 2027), cari)).Should().Be((1000m, "Debit", "Calculated", false));
    }

    [Fact]
    public async Task Fatura_duzenlemesi_de_devri_guncel_degil_yapar()
    {
        var token = await TokenAsync();
        var cari = await CariAsync(token, "Deniz Gıda", "1111111114");
        object Invoice(decimal price) => new
        {
            cariId = cari, direction = "Sales", kind = "Normal", invoiceNo = "SAT1", invoiceDate = "2026-10-10",
            lines = new[] { new { description = "Mal", quantity = 1, unitCode = "C62", unitPrice = price, discountType = "None", discountValue = 0, vatRate = 0 } },
        };
        var created = await _api.PostAsync(token, "/api/v1/invoices", Invoice(100m));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var invoiceId = (await TestApi.ReadJsonAsync(created)).GetProperty("id").GetGuid();
        await RunAsync(token, 2027);

        (await _api.PutAsync(token, $"/api/v1/invoices/{invoiceId}", Invoice(150m))).StatusCode.Should().Be(HttpStatusCode.OK);
        Read(For(await ListAsync(token, 2027), cari)).Stale.Should().BeTrue();
        await RunAsync(token, 2027);
        Read(For(await ListAsync(token, 2027), cari)).Should().Be((150m, "Debit", "Calculated", false));
    }

    [Fact]
    public async Task Zincir_2025_degisirse_2026_ve_2027_devirleri_guncellenir()
    {
        var token = await TokenAsync();
        var cari = await CariAsync(token, "Deniz Gıda", "1111111114");
        await TxAsync(token, cari, 100m, "2025-05-01");
        await TxAsync(token, cari, 20m, "2026-05-01");
        await RunAsync(token, 2026);
        await RunAsync(token, 2027);
        Read(For(await ListAsync(token, 2026), cari)).Amount.Should().Be(100m);
        Read(For(await ListAsync(token, 2027), cari)).Amount.Should().Be(120m);

        await TxAsync(token, cari, -500m, "2025-12-31");
        Read(For(await ListAsync(token, 2026), cari)).Stale.Should().BeTrue();
        Read(For(await ListAsync(token, 2027), cari)).Stale.Should().BeTrue();
        (await StatusAsync(token, 2027)).GetProperty("staleYears").EnumerateArray().Select(y => y.GetInt32()).Should().Equal(2026, 2027);

        var result = await RunAsync(token, 2026);
        result.GetProperty("yearsProcessed").EnumerateArray().Select(y => y.GetInt32()).Should().Equal(2026, 2027);
        Read(For(await ListAsync(token, 2026), cari)).Should().Be((400m, "Credit", "Calculated", false));
        Read(For(await ListAsync(token, 2027), cari)).Should().Be((380m, "Credit", "Calculated", false));
        (await StatusAsync(token, 2027)).GetProperty("staleYears").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task Onceki_yil_verisi_yokken_elle_devir_girilir_ve_hareketlerin_ilk_satiri_olur()
    {
        var token = await TokenAsync();
        var cari = await CariAsync(token, "Yeni Geçen A.Ş.", "1111111114");
        await TxAsync(token, cari, -200m, "2027-03-01");

        var put = await _api.PutAsync(token, "/api/v1/carry-overs/manual", new { cariId = cari, year = 2027, amount = 1500.25m, debitCredit = "Debit" });
        put.StatusCode.Should().Be(HttpStatusCode.OK, await put.Content.ReadAsStringAsync(Ct));
        Read(await TestApi.ReadJsonAsync(put)).Should().Be((1500.25m, "Debit", "Manual", false));

        var list = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{cari}/transactions"));
        var first = list.GetProperty("items")[0];
        first.GetProperty("type").GetString().Should().Be("CarryOver");
        first.GetProperty("date").GetString().Should().Be("2027-01-01");
        first.GetProperty("balance").GetDecimal().Should().Be(1500.25m);
        list.GetProperty("items")[1].GetProperty("balance").GetDecimal().Should().Be(1300.25m);

        // Güncelleme tek kayıt ve tek hareket bırakır; devir hareketi hareket uçlarından değiştirilemez.
        await _api.PutAsync(token, "/api/v1/carry-overs/manual", new { cariId = cari, year = 2027, amount = 900m, debitCredit = "Credit" });
        (await ListAsync(token, 2027)).Should().ContainSingle();
        var items = (await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{cari}/transactions"))).GetProperty("items");
        items.GetArrayLength().Should().Be(2);
        var txId = items[0].GetProperty("id").GetGuid();
        var edit = await _api.DeleteAsync(token, $"/api/v1/transactions/{txId}");
        edit.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TestApi.ErrorCodeAsync(edit)).Should().Be("TRANSACTION_MANAGED_BY_CARRY_OVER");
        (await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{cari}/balance")))
            .GetProperty("balance").GetDecimal().Should().Be(-1100m);

        // Silinince hareketi de gider.
        var id = (await ListAsync(token, 2027))[0].GetProperty("id").GetGuid();
        (await _api.DeleteAsync(token, $"/api/v1/carry-overs/{id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{cari}/balance")))
            .GetProperty("balance").GetDecimal().Should().Be(-200m);
    }

    [Fact]
    public async Task Onceki_yil_hareketi_olan_cariye_elle_devir_girilemez()
    {
        var token = await TokenAsync();
        var cari = await CariAsync(token, "Deniz Gıda", "1111111114");
        await TxAsync(token, cari, 10m, "2026-12-31");
        var put = await _api.PutAsync(token, "/api/v1/carry-overs/manual", new { cariId = cari, year = 2027, amount = 5m, debitCredit = "Debit" });
        put.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TestApi.ErrorCodeAsync(put)).Should().Be("CARRY_OVER_HAS_PRIOR_DATA");
    }

    [Fact]
    public async Task Elle_devir_yeniden_hesaplamada_onaysiz_ezilmez_onayla_ezilir()
    {
        var token = await TokenAsync();
        var cari = await CariAsync(token, "Deniz Gıda", "1111111114");
        var put = await _api.PutAsync(token, "/api/v1/carry-overs/manual", new { cariId = cari, year = 2027, amount = 1000m, debitCredit = "Debit" });
        put.StatusCode.Should().Be(HttpStatusCode.OK);

        // Önceki yıl verisi yokken devir yapmak elle devre dokunmaz.
        var noConflict = await RunAsync(token, 2027);
        noConflict.GetProperty("manualConflicts").GetArrayLength().Should().Be(0);
        Read(For(await ListAsync(token, 2027), cari)).Should().Be((1000m, "Debit", "Manual", false));

        // Sonradan 2026 verisi girildi: hesaplanan (250 A) elle girilenden (1000 B) farklı.
        await TxAsync(token, cari, -250m, "2026-08-08");
        var result = await RunAsync(token, 2027);
        var conflict = result.GetProperty("manualConflicts").EnumerateArray().Single();
        conflict.GetProperty("manualAmount").GetDecimal().Should().Be(1000m);
        conflict.GetProperty("calculatedAmount").GetDecimal().Should().Be(250m);
        conflict.GetProperty("calculatedDebitCredit").GetString().Should().Be("Credit");
        var kept = Read(For(await ListAsync(token, 2027), cari));
        kept.Should().Be((1000m, "Debit", "Manual", true));
        (await StatusAsync(token, 2027)).GetProperty("isStale").GetBoolean().Should().BeTrue();

        // Kullanıcı onayıyla ezilir; elle devir hareketi kalkar, bakiye sadece gerçek hareketlerden oluşur.
        var overwritten = await RunAsync(token, 2027, overwriteManual: true);
        overwritten.GetProperty("manualConflicts").GetArrayLength().Should().Be(0);
        Read(For(await ListAsync(token, 2027), cari)).Should().Be((250m, "Credit", "Calculated", false));
        (await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{cari}/balance")))
            .GetProperty("balance").GetDecimal().Should().Be(-250m);
        (await StatusAsync(token, 2027)).GetProperty("isStale").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Hatirlatma_sadece_onceki_yilda_hareketi_olan_sirkette_cikar_ve_devirle_kaybolur()
    {
        var token = await TokenAsync();
        var cari = await CariAsync(token, "Deniz Gıda", "1111111114");

        var empty = await StatusAsync(token, 2027);
        empty.GetProperty("isDone").GetBoolean().Should().BeFalse();
        empty.GetProperty("needsReminder").GetBoolean().Should().BeFalse("önceki yılda hareket yok");

        await TxAsync(token, cari, 10m, "2027-01-05");
        (await StatusAsync(token, 2027)).GetProperty("needsReminder").GetBoolean().Should().BeFalse();

        await TxAsync(token, cari, 10m, "2026-07-07");
        var reminder = await StatusAsync(token, 2027);
        reminder.GetProperty("isDone").GetBoolean().Should().BeFalse();
        reminder.GetProperty("needsReminder").GetBoolean().Should().BeTrue();

        await RunAsync(token, 2027);
        var done = await StatusAsync(token, 2027);
        done.GetProperty("isDone").GetBoolean().Should().BeTrue();
        done.GetProperty("needsReminder").GetBoolean().Should().BeFalse();
        done.GetProperty("carryOverCount").GetInt32().Should().Be(1);
    }

    [Theory]
    [InlineData(1999)]
    [InlineData(2100)]
    public async Task Gecersiz_yil_reddedilir(int year)
    {
        var token = await TokenAsync();
        var response = await _api.PostAsync(token, $"/api/v1/carry-overs/{year}/run", new { });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Kiraci_izolasyonu_baska_sirketin_devri_gorunmez_ve_hesaba_girmez()
    {
        var tokenA = await TokenAsync("ayse@a.com", "1234567890");
        var cariA = await CariAsync(tokenA, "A Cari", "1111111114");
        await TxAsync(tokenA, cariA, 100m, "2026-01-01");
        await RunAsync(tokenA, 2027);

        var tokenB = await TokenAsync("mehmet@b.com", "3333333339");
        (await ListAsync(tokenB, 2027)).Should().BeEmpty();
        var statusB = await StatusAsync(tokenB, 2027);
        statusB.GetProperty("isDone").GetBoolean().Should().BeFalse();
        statusB.GetProperty("needsReminder").GetBoolean().Should().BeFalse();
        (await RunAsync(tokenB, 2027)).GetProperty("created").GetInt32().Should().Be(0);

        var idA = (await ListAsync(tokenA, 2027))[0].GetProperty("id").GetGuid();
        (await _api.DeleteAsync(tokenB, $"/api/v1/carry-overs/{idA}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var manual = await _api.PutAsync(tokenB, "/api/v1/carry-overs/manual", new { cariId = cariA, year = 2027, amount = 1m, debitCredit = "Debit" });
        manual.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ListAsync(tokenA, 2027)).Should().ContainSingle();
    }
}
