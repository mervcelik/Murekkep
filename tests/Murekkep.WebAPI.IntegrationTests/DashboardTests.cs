using System.Net;
using System.Text.Json;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;
using static Murekkep.WebAPI.IntegrationTests.Infrastructure.Fixtures;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// Faz 7 ana ekran özeti (<c>GET /dashboard/summary</c>): bakiye toplamları, bu ay satış/alış (K-041), vade pencereleri
/// (7 gün, bugün dahil; geçmiş 30 gün, K-073), son 5 fatura, boş şirket ve kiracı izolasyonu. Tarihler bugüne göre kurulur.
/// </summary>
public sealed class DashboardTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);
    private Fixtures F => new(_api);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<JsonElement> SummaryAsync(string token)
    {
        var response = await _api.GetAsync(token, "/api/v1/dashboard/summary");
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return await TestApi.ReadJsonAsync(response);
    }

    private static decimal Dec(JsonElement e, string name) => e.GetProperty(name).GetDecimal();

    private static (decimal, decimal, decimal) Split(JsonElement e) => (Dec(e, "net"), Dec(e, "vat"), Dec(e, "gross"));

    [Fact]
    public async Task Ozet_bakiyeler_bu_ay_vade_pencereleri_ve_son_faturalar_dogru()
    {
        var t = Today();
        var lastYear = t.AddYears(-1);
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        var deniz = await F.CariAsync(token, "Çağ Deniz Gıda Ltd. Şti.", "1111111114");
        var bora = await F.CariAsync(token, "Bora Yapı A.Ş.", "2222222224");
        var ece = await F.CariAsync(token, "Ece Kırtasiye", "3333333339");

        // Bu ay: satış 1000/200/1200 − iade 100/20/120 = 900/180/1080; alış 500/50/550
        await F.InvoiceAsync(token, deniz, "Sales", "Normal", "S-1", t, t.AddDays(7), [new("Un", 10, 100, 20)]);
        await F.InvoiceAsync(token, deniz, "Sales", "Return", "SR-1", t, null, [new("Un", 1, 100, 20)]);
        await F.InvoiceAsync(token, bora, "Purchase", "Normal", "P-1", t, null, [new("Demir", 1, 500, 10)]);
        // Geçen yıl: bu aya girmez, son faturalarda sırayla görünür
        await F.InvoiceAsync(token, deniz, "Sales", "Normal", "ESKI-1", lastYear, null, [new("Un", 3, 100, 0)]);
        await F.InvoiceAsync(token, ece, "Sales", "Normal", "ESKI-2", lastYear.AddDays(1), null, [new("Kalem", 1, 50, 0)]);
        await F.InvoiceAsync(token, ece, "Sales", "Normal", "ESKI-3", lastYear.AddDays(2), null, [new("Kalem", 1, 50, 0)]);

        // Vade pencereleri: yaklaşan = bugün..bugün+7, geçmiş = bugün−30..bugün−1
        await F.TxAsync(token, deniz, "ReceivedCheque", 70, t, t, "CK-BUGUN");
        await F.TxAsync(token, bora, "IssuedNote", 40, t, t.AddDays(8), "SN-8GUN");
        await F.TxAsync(token, deniz, "ReceivedNote", 30, t.AddDays(-40), t.AddDays(-30), "SN-30GUN");
        await F.TxAsync(token, bora, "IssuedCheque", 20, t.AddDays(-40), t.AddDays(-31), "CK-31GUN");
        await F.TxAsync(token, deniz, "ReceivedCheque", 10, t.AddDays(-5), t.AddDays(-1), "CK-DUN");

        var s = await SummaryAsync(token);
        s.GetProperty("today").GetString().Should().Be(Iso(t));

        // Deniz: 1200 − 120 + 300 − 70 − 30 − 10 = 1270; Ece: 100; Bora: −550 + 40 + 20 = −490
        Dec(s, "totalReceivable").Should().Be(1370m);
        Dec(s, "totalPayable").Should().Be(490m);

        var sales = s.GetProperty("monthSales");
        Split(sales).Should().Be((900m, 180m, 1080m));
        (Dec(sales, "net") + Dec(sales, "vat")).Should().Be(Dec(sales, "gross"));
        Split(s.GetProperty("monthPurchases")).Should().Be((500m, 50m, 550m));
        s.GetProperty("monthStart").GetString().Should().Be(Iso(new DateOnly(t.Year, t.Month, 1)));

        var upcoming = s.GetProperty("upcoming");
        upcoming.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("documentNo").GetString())
            .Should().Equal("CK-BUGUN", "S-1");
        (upcoming.GetProperty("count").GetInt32(), Dec(upcoming, "receivableTotal"), Dec(upcoming, "payableTotal")).Should().Be((2, 1270m, 0m));
        upcoming.GetProperty("items")[1].GetProperty("daysLeft").GetInt32().Should().Be(7);

        var overdue = s.GetProperty("overdue");
        overdue.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("documentNo").GetString())
            .Should().Equal("SN-30GUN", "CK-DUN");
        (overdue.GetProperty("count").GetInt32(), Dec(overdue, "receivableTotal")).Should().Be((2, 40m));
        overdue.GetProperty("items")[0].GetProperty("daysLeft").GetInt32().Should().Be(-30);

        s.GetProperty("lastInvoices").EnumerateArray().Select(i => i.GetProperty("invoiceNo").GetString())
            .Should().Equal("P-1", "SR-1", "S-1", "ESKI-3", "ESKI-2");

        s.GetProperty("carryOver").GetProperty("year").GetInt32().Should().Be(t.Year);
        s.GetProperty("carryOver").GetProperty("needsReminder").GetBoolean().Should().BeTrue("geçen yıl hareket var, devir yapılmadı");
    }

    [Fact]
    public async Task Bos_sirkette_tum_degerler_sifir_ve_listeler_bos_kiraci_izolasyonu()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        var cari = await F.CariAsync(token, "Bora Yapı A.Ş.", "2222222224");
        await F.InvoiceAsync(token, cari, "Sales", "Normal", "S-1", Today(), Today(), [new("Un", 1, 100, 20)]);

        var (other, _) = await F.CompanyAsync("mehmet@baska.com", "9876543217", "Başka Ltd.");
        var s = await SummaryAsync(other);

        (Dec(s, "totalReceivable"), Dec(s, "totalPayable")).Should().Be((0m, 0m));
        Split(s.GetProperty("monthSales")).Should().Be((0m, 0m, 0m));
        Split(s.GetProperty("monthPurchases")).Should().Be((0m, 0m, 0m));
        s.GetProperty("upcoming").GetProperty("count").GetInt32().Should().Be(0);
        s.GetProperty("upcoming").GetProperty("items").GetArrayLength().Should().Be(0);
        s.GetProperty("overdue").GetProperty("items").GetArrayLength().Should().Be(0);
        s.GetProperty("lastInvoices").GetArrayLength().Should().Be(0);
        s.GetProperty("carryOver").GetProperty("needsReminder").GetBoolean().Should().BeFalse();

        var mine = await SummaryAsync(token);
        Dec(mine, "totalReceivable").Should().Be(120m);
        mine.GetProperty("lastInvoices").GetArrayLength().Should().Be(1);

        var admin = await _api.LoginAdminAsync();
        (await _api.GetAsync(admin.AccessToken, "/api/v1/dashboard/summary")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
