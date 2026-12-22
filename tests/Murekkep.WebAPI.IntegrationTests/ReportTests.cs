using System.Diagnostics;
using System.Net;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.Data.SqlClient;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;
using static Murekkep.WebAPI.IntegrationTests.Infrastructure.Fixtures;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// Faz 7 raporları: elle hesaplanmış veri setiyle (aşağıdaki yorumlar) beklenen toplamlar, Excel çıktısı, doğrulama,
/// kiracı izolasyonu ve birim fiyat arama performansı.
/// </summary>
public sealed class ReportTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);
    private Fixtures F => new(_api);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static DateOnly D(int month, int day, int year = 2026) => new(year, month, day);

    private sealed record Seed(string Token, Guid CompanyId, Guid Deniz, Guid Bora, Guid Ece);

    /// <summary>
    /// Deniz (müşteri), Bora (tedarikçi), Ece (hareketsiz).
    /// S-1  satış 15.01  vade 15.02: ÇİMENTO 50 KG 10×100 %20 (1000/200) + Kum 2×50 %10 (100/10) → 1100 / 210 / 1310
    /// S-2  satış 10.02  vade 10.03: Portland Çimentosu 5×120 %10 isk. %20 → 540 / 108 / 648
    /// SR-1 satış iade 20.02: Çimento 50 kg 1×100 %20 → 100 / 20 / 120
    /// P-1  alış 20.01  vade 20.02: çimento torba 100×80 %20, tevkifat 5/10 → 8000 / 1600 / 9600, tevkifat 800, cari 8800
    /// P-2  alış 05.02: Demir 1×1000 %10 → 1000 / 100 / 1100
    /// P-3  alış 30.12.2025: Çimento 1×70 %20 → 70 / 14 / 84
    /// Hareketler: Deniz tahsilat 500 (01.03), alınan çek 400 (01.03, vade 01.06); Bora ödeme 3000 (05.03),
    /// verilen senet 250 (05.03, vade 05.05).
    /// </summary>
    private async Task<Seed> SeedAsync()
    {
        var (token, companyId) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        var deniz = await F.CariAsync(token, "Çağ Deniz Gıda Ltd. Şti.", "1111111114");
        var bora = await F.CariAsync(token, "Bora Yapı A.Ş.", "2222222224");
        var ece = await F.CariAsync(token, "Ece Kırtasiye", "3333333339");

        await F.InvoiceAsync(token, deniz, "Sales", "Normal", "S-1", D(1, 15), D(2, 15),
            [new("ÇİMENTO 50 KG", 10, 100, 20), new("Kum", 2, 50, 10)]);
        await F.InvoiceAsync(token, deniz, "Sales", "Normal", "S-2", D(2, 10), D(3, 10),
            [new("Portland Çimentosu", 5, 120, 20, "Rate", 10)]);
        await F.InvoiceAsync(token, deniz, "Sales", "Return", "SR-1", D(2, 20), null, [new("Çimento 50 kg", 1, 100, 20)]);
        await F.InvoiceAsync(token, bora, "Purchase", "Normal", "P-1", D(1, 20), D(2, 20), [new("çimento torba", 100, 80, 20)],
            withholdingTenths: 5);
        await F.InvoiceAsync(token, bora, "Purchase", "Normal", "P-2", D(2, 5), null, [new("Demir", 1, 1000, 10)]);
        await F.InvoiceAsync(token, bora, "Purchase", "Normal", "P-3", D(12, 30, 2025), null, [new("Çimento", 1, 70, 20)]);

        await F.TxAsync(token, deniz, "Collection", 500, D(3, 1));
        await F.TxAsync(token, deniz, "ReceivedCheque", 400, D(3, 1), D(6, 1), "CK-1");
        await F.TxAsync(token, bora, "Payment", 3000, D(3, 5));
        await F.TxAsync(token, bora, "IssuedNote", 250, D(3, 5), D(5, 5), "SN-1");
        return new Seed(token, companyId, deniz, bora, ece);
    }

    private async Task<JsonElement> GetOkAsync(string token, string url)
    {
        var response = await _api.GetAsync(token, url);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return await TestApi.ReadJsonAsync(response);
    }

    private static decimal Dec(JsonElement e, string name) => e.GetProperty(name).GetDecimal();

    private static List<JsonElement> Items(JsonElement e) => e.GetProperty("items").EnumerateArray().ToList();

    [Fact]
    public async Task Cari_bakiye_listesi_tarih_yon_ve_arama_filtreleriyle_dogru()
    {
        var s = await SeedAsync();

        // Deniz: borç 1310 + 648 = 1958, alacak 120 + 500 + 400 = 1020 → 938 (B)
        // Bora: borç 3000 + 250 = 3250, alacak 8800 + 1100 + 84 = 9984 → -6734 (A)
        var all = await GetOkAsync(s.Token, "/api/v1/reports/cari-balances");
        Items(all).Select(r => r.GetProperty("title").GetString()).Should().Equal("Bora Yapı A.Ş.", "Çağ Deniz Gıda Ltd. Şti.");
        var deniz = Items(all)[1];
        (Dec(deniz, "totalDebit"), Dec(deniz, "totalCredit"), Dec(deniz, "balance")).Should().Be((1958m, 1020m, 938m));
        Dec(Items(all)[0], "balance").Should().Be(-6734m);
        var summary = all.GetProperty("summary");
        (summary.GetProperty("cariCount").GetInt32(), Dec(summary, "totalReceivable"), Dec(summary, "totalPayable"), Dec(summary, "netBalance"))
            .Should().Be((2, 938m, 6734m, -5796m));

        var asOf = await GetOkAsync(s.Token, "/api/v1/reports/cari-balances?asOf=2026-01-31");
        Items(asOf).Select(r => Dec(r, "balance")).Should().Equal(-8884m, 1310m);

        var debit = await GetOkAsync(s.Token, "/api/v1/reports/cari-balances?side=Debit");
        Items(debit).Should().ContainSingle().Which.GetProperty("cariId").GetGuid().Should().Be(s.Deniz);
        Dec(debit.GetProperty("summary"), "totalPayable").Should().Be(0m);

        var withZero = await GetOkAsync(s.Token, "/api/v1/reports/cari-balances?includeZero=true");
        Items(withZero).Should().HaveCount(3);
        Items(withZero).Should().Contain(r => r.GetProperty("cariId").GetGuid() == s.Ece && r.GetProperty("balance").GetDecimal() == 0m);

        var search = await GetOkAsync(s.Token, "/api/v1/reports/cari-balances?search=DENİZ");
        Items(search).Should().ContainSingle().Which.GetProperty("cariId").GetGuid().Should().Be(s.Deniz);
    }

    [Fact]
    public async Task Fatura_listesi_iadeler_eksi_ve_toplamlar_dogru()
    {
        var s = await SeedAsync();

        var sales = await GetOkAsync(s.Token, "/api/v1/reports/invoices?direction=Sales&from=2026-01-01&to=2026-12-31");
        Items(sales).Select(r => r.GetProperty("invoiceNo").GetString()).Should().Equal("S-1", "S-2", "SR-1");
        Items(sales).Select(r => Dec(r, "netTotal")).Should().Equal(1100m, 540m, -100m);
        var ss = sales.GetProperty("summary");
        (ss.GetProperty("count").GetInt32(), ss.GetProperty("returnCount").GetInt32()).Should().Be((3, 1));
        (Dec(ss, "netTotal"), Dec(ss, "vatTotal"), Dec(ss, "grandTotal"), Dec(ss, "withholdingTotal"), Dec(ss, "payableTotal"))
            .Should().Be((1540m, 298m, 1838m, 0m, 1838m));

        var purchases = await GetOkAsync(s.Token, "/api/v1/reports/invoices?direction=Purchase&from=2026-01-01&to=2026-12-31");
        Items(purchases).Select(r => r.GetProperty("invoiceNo").GetString()).Should().Equal("P-1", "P-2");
        var ps = purchases.GetProperty("summary");
        (Dec(ps, "netTotal"), Dec(ps, "vatTotal"), Dec(ps, "grandTotal"), Dec(ps, "withholdingTotal"), Dec(ps, "payableTotal"))
            .Should().Be((9000m, 1700m, 10700m, 800m, 9900m));

        var returns = await GetOkAsync(s.Token, "/api/v1/reports/invoices?direction=Sales&from=2026-01-01&to=2026-12-31&kind=Return");
        Items(returns).Should().ContainSingle().Which.GetProperty("grandTotal").GetDecimal().Should().Be(-120m);

        var paged = await GetOkAsync(s.Token, "/api/v1/reports/invoices?direction=Sales&from=2026-01-01&to=2026-12-31&pageSize=2&page=2");
        Items(paged).Should().ContainSingle();
        paged.GetProperty("totalCount").GetInt32().Should().Be(3);
        Dec(paged.GetProperty("summary"), "netTotal").Should().Be(1540m, "özet sayfadan bağımsız, tüm filtrelenmiş kümeden");
    }

    [Fact]
    public async Task Aylik_ozet_ve_kdv_ozeti_dogru()
    {
        var s = await SeedAsync();

        var monthly = await GetOkAsync(s.Token, "/api/v1/reports/monthly?year=2026");
        var months = monthly.GetProperty("months").EnumerateArray().ToList();
        months.Should().HaveCount(12);
        Split(months[0].GetProperty("sales")).Should().Be((1100m, 210m, 1310m));
        Split(months[0].GetProperty("purchases")).Should().Be((8000m, 1600m, 9600m));
        Split(months[1].GetProperty("sales")).Should().Be((440m, 88m, 528m));
        Split(months[1].GetProperty("purchases")).Should().Be((1000m, 100m, 1100m));
        Split(months[2].GetProperty("sales")).Should().Be((0m, 0m, 0m));
        Split(monthly.GetProperty("salesTotal")).Should().Be((1540m, 298m, 1838m));
        Split(monthly.GetProperty("purchasesTotal")).Should().Be((9000m, 1700m, 10700m));

        var vat = await GetOkAsync(s.Token, "/api/v1/reports/vat?from=2026-01-01&to=2026-12-31");
        vat.GetProperty("rows").EnumerateArray()
            .Select(r => (r.GetProperty("direction").GetString(), r.GetProperty("vatRate").GetInt32(), Dec(r, "net"), Dec(r, "vat")))
            .Should().Equal(
                ("Sales", 20, 1440m, 288m), ("Sales", 10, 100m, 10m),
                ("Purchase", 20, 8000m, 1600m), ("Purchase", 10, 1000m, 100m));
        vat.GetProperty("totals").EnumerateArray()
            .Select(t => (t.GetProperty("direction").GetString(), Dec(t, "net"), Dec(t, "vat"), Dec(t, "withholding")))
            .Should().Equal(("Sales", 1540m, 298m, 0m), ("Purchase", 9000m, 1700m, 800m));

        var december = await GetOkAsync(s.Token, "/api/v1/reports/vat?from=2025-12-01&to=2025-12-31");
        december.GetProperty("rows").EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("vat").GetDecimal().Should().Be(14m);
    }

    private static (decimal, decimal, decimal) Split(JsonElement e) => (Dec(e, "net"), Dec(e, "vat"), Dec(e, "gross"));

    [Fact]
    public async Task Vade_raporu_yon_ve_tur_filtreleriyle_dogru()
    {
        var s = await SeedAsync();

        var all = await GetOkAsync(s.Token, "/api/v1/reports/due?from=2026-01-01&to=2026-12-31");
        Items(all).Select(r => (r.GetProperty("dueDate").GetString(), r.GetProperty("documentNo").GetString(), Dec(r, "amount"), r.GetProperty("side").GetString()))
            .Should().Equal(
                ("2026-02-15", "S-1", 1310m, "Receivable"),
                ("2026-02-20", "P-1", 8800m, "Payable"),
                ("2026-03-10", "S-2", 648m, "Receivable"),
                ("2026-05-05", "SN-1", 250m, "Payable"),
                ("2026-06-01", "CK-1", 400m, "Receivable"));
        var today = Today();
        Items(all)[0].GetProperty("daysLeft").GetInt32().Should().Be(D(2, 15).DayNumber - today.DayNumber);
        var summary = all.GetProperty("summary");
        (summary.GetProperty("count").GetInt32(), Dec(summary, "receivableTotal"), Dec(summary, "payableTotal")).Should().Be((5, 2358m, 9050m));
        summary.GetProperty("overdueCount").GetInt32().Should().Be(5, "test tarihi 2026-06-01'den sonra");
        Dec(summary, "overdueTotal").Should().Be(11408m);

        var cheques = await GetOkAsync(s.Token, "/api/v1/reports/due?from=2026-01-01&to=2026-12-31&side=Receivable&kind=Cheque");
        Items(cheques).Should().ContainSingle().Which.GetProperty("documentNo").GetString().Should().Be("CK-1");

        var payable = await GetOkAsync(s.Token, $"/api/v1/reports/due?from=2026-01-01&to=2026-12-31&side=Payable&cariId={s.Bora}");
        Items(payable).Select(r => r.GetProperty("documentNo").GetString()).Should().Equal("P-1", "SN-1");

        var window = await GetOkAsync(s.Token, "/api/v1/reports/due?from=2026-02-16&to=2026-03-10");
        Items(window).Select(r => r.GetProperty("documentNo").GetString()).Should().Equal("P-1", "S-2");
    }

    [Fact]
    public async Task Birim_fiyat_aramasi_turkce_buyuk_kucuk_harf_duyarsiz_ve_istatistikler_dogru()
    {
        var s = await SeedAsync();

        var result = await GetOkAsync(s.Token, "/api/v1/reports/unit-prices?q=%C3%87%C4%B0MENTO");
        Items(result).Select(r => r.GetProperty("invoiceNo").GetString()).Should().Equal("SR-1", "S-2", "P-1", "S-1", "P-3");
        Items(result).Should().Contain(r => r.GetProperty("description").GetString() == "çimento torba");
        var p1 = Items(result).Single(r => r.GetProperty("invoiceNo").GetString() == "P-1");
        (p1.GetProperty("cariTitle").GetString(), Dec(p1, "quantity"), p1.GetProperty("unitName").GetString(), Dec(p1, "unitPrice"), p1.GetProperty("vatRate").GetInt32())
            .Should().Be(("Bora Yapı A.Ş.", 100m, "Adet", 80m, 20));
        var s2 = Items(result).Single(r => r.GetProperty("invoiceNo").GetString() == "S-2");
        (s2.GetProperty("discountType").GetString(), Dec(s2, "discountValue")).Should().Be(("Rate", 10m));

        // İstatistikler iade hariç: 100, 120, 80, 70
        var summary = result.GetProperty("summary");
        summary.GetProperty("count").GetInt32().Should().Be(5);
        (Dec(summary, "minPrice"), Dec(summary, "maxPrice"), Dec(summary, "averagePrice"), Dec(summary, "lastPrice"), Dec(summary, "totalQuantity"))
            .Should().Be((70m, 120m, 92.5m, 120m, 116m));
        summary.GetProperty("lastDate").GetString().Should().Be("2026-02-10");

        var lower = await GetOkAsync(s.Token, "/api/v1/reports/unit-prices?q=%C3%A7imento");
        lower.GetProperty("totalCount").GetInt32().Should().Be(5);

        var purchases = await GetOkAsync(s.Token, "/api/v1/reports/unit-prices?q=%C3%A7imento&direction=Purchase");
        var ps = purchases.GetProperty("summary");
        Items(purchases).Select(r => r.GetProperty("invoiceNo").GetString()).Should().Equal("P-1", "P-3");
        (Dec(ps, "minPrice"), Dec(ps, "maxPrice"), Dec(ps, "averagePrice"), Dec(ps, "lastPrice"), Dec(ps, "totalQuantity"))
            .Should().Be((70m, 80m, 75m, 80m, 101m));

        var sales2026 = await GetOkAsync(s.Token, $"/api/v1/reports/unit-prices?q=%C3%A7imento&direction=Sales&from=2026-02-01&to=2026-02-28&cariId={s.Deniz}");
        Items(sales2026).Select(r => r.GetProperty("invoiceNo").GetString()).Should().Equal("SR-1", "S-2");
        (Dec(sales2026.GetProperty("summary"), "averagePrice"), Dec(sales2026.GetProperty("summary"), "lastPrice")).Should().Be((120m, 120m));

        var none = await GetOkAsync(s.Token, "/api/v1/reports/unit-prices?q=bulunmayan");
        none.GetProperty("totalCount").GetInt32().Should().Be(0);
        var empty = none.GetProperty("summary");
        empty.GetProperty("minPrice").ValueKind.Should().Be(JsonValueKind.Null);
        empty.GetProperty("lastPrice").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Raporlar_excel_olarak_iner_ve_degerler_sayi_hucresidir()
    {
        var s = await SeedAsync();

        var invoices = await _api.GetAsync(s.Token, "/api/v1/reports/invoices?direction=Sales&from=2026-01-01&to=2026-12-31&format=xlsx");
        invoices.StatusCode.Should().Be(HttpStatusCode.OK);
        invoices.Content.Headers.ContentType!.MediaType.Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        invoices.Content.Headers.ContentDisposition!.FileName.Should().Be("Fatura-Listesi-Satis-2026-01-01_2026-12-31.xlsx");
        using (var book = new XLWorkbook(new MemoryStream(await invoices.Content.ReadAsByteArrayAsync(Ct))))
        {
            var ws = book.Worksheets.First();
            ws.Cell(1, 1).GetString().Should().Be("Fatura Listesi — Satış");
            var header = ws.CellsUsed(c => c.GetString() == "Fatura no").Single().Address.RowNumber;
            ws.Cell(header + 1, 2).GetString().Should().Be("S-1");
            ws.Cell(header + 1, 1).GetDateTime().Should().Be(new DateTime(2026, 1, 15));
            ws.Cell(header + 3, 6).GetValue<decimal>().Should().Be(-100m);
            ws.Cell(header + 4, 1).GetString().Should().Be("Toplam");
            ws.Cell(header + 4, 8).GetValue<decimal>().Should().Be(1838m);
        }

        foreach (var url in new[]
                 {
                     "/api/v1/reports/cari-balances?format=xlsx",
                     "/api/v1/reports/monthly?year=2026&format=xlsx",
                     "/api/v1/reports/vat?from=2026-01-01&to=2026-12-31&format=xlsx",
                     "/api/v1/reports/due?from=2026-01-01&to=2026-12-31&format=xlsx",
                     "/api/v1/reports/unit-prices?q=%C3%A7imento&format=xlsx",
                     $"/api/v1/cariler/{s.Deniz}/statement?year=2026&format=xlsx",
                 })
        {
            var response = await _api.GetAsync(s.Token, url);
            response.StatusCode.Should().Be(HttpStatusCode.OK, url);
            using var book = new XLWorkbook(new MemoryStream(await response.Content.ReadAsByteArrayAsync(Ct)));
            book.Worksheets.First().LastRowUsed()!.RowNumber().Should().BeGreaterThan(3, url);
        }

        var monthly = await _api.GetAsync(s.Token, "/api/v1/reports/monthly?year=2026&format=xlsx");
        using (var book = new XLWorkbook(new MemoryStream(await monthly.Content.ReadAsByteArrayAsync(Ct))))
        {
            var ws = book.Worksheets.First();
            var total = ws.CellsUsed(c => c.GetString() == "Toplam").Single().Address.RowNumber;
            ws.Cell(total, 2).GetValue<decimal>().Should().Be(1540m);
            ws.Cell(total, 7).GetValue<decimal>().Should().Be(10700m);
        }

        var statement = await _api.GetAsync(s.Token, $"/api/v1/cariler/{s.Deniz}/statement?year=2026&format=xlsx");
        statement.Content.Headers.ContentDisposition!.FileName.Should().Be("Ekstre-2026-Cag-Deniz-Gida-Ltd-Sti.xlsx");
        using (var book = new XLWorkbook(new MemoryStream(await statement.Content.ReadAsByteArrayAsync(Ct))))
        {
            var ws = book.Worksheets.First();
            var total = ws.CellsUsed(c => c.GetString() == "Toplam").Single().Address.RowNumber;
            ws.Cell(total, 8).GetValue<decimal>().Should().Be(938m);
            ws.Cell(total, 9).GetString().Should().Be("B");
        }
    }

    [Fact]
    public async Task Gecersiz_filtreler_400_doner()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");

        foreach (var url in new[]
                 {
                     "/api/v1/reports/unit-prices?q=%C3%A7",
                     "/api/v1/reports/unit-prices?q=%20%20",
                     "/api/v1/reports/invoices?direction=Sales&from=2026-02-01&to=2026-01-01",
                     "/api/v1/reports/monthly?year=1999",
                     "/api/v1/reports/vat?from=2026-02-01&to=2026-01-01",
                     "/api/v1/reports/due?from=2026-01-01&to=2026-12-31&pageSize=1000",
                     "/api/v1/reports/cari-balances?side=Kenar",
                 })
        {
            var response = await _api.GetAsync(token, url);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, url);
        }
    }

    [Fact]
    public async Task Raporlar_kiraci_izolasyonu_ve_admin_403()
    {
        await SeedAsync();
        var (other, _) = await F.CompanyAsync("mehmet@baska.com", "9876543217", "Başka Ltd.");

        (await GetOkAsync(other, "/api/v1/reports/cari-balances")).GetProperty("totalCount").GetInt32().Should().Be(0);
        (await GetOkAsync(other, "/api/v1/reports/invoices?direction=Sales&from=2026-01-01&to=2026-12-31")).GetProperty("totalCount").GetInt32().Should().Be(0);
        Split((await GetOkAsync(other, "/api/v1/reports/monthly?year=2026")).GetProperty("salesTotal")).Should().Be((0m, 0m, 0m));
        (await GetOkAsync(other, "/api/v1/reports/vat?from=2026-01-01&to=2026-12-31")).GetProperty("rows").GetArrayLength().Should().Be(0);
        (await GetOkAsync(other, "/api/v1/reports/due?from=2026-01-01&to=2026-12-31")).GetProperty("totalCount").GetInt32().Should().Be(0);
        (await GetOkAsync(other, "/api/v1/reports/unit-prices?q=%C3%A7imento")).GetProperty("totalCount").GetInt32().Should().Be(0);

        var admin = await _api.LoginAdminAsync();
        (await _api.GetAsync(admin.AccessToken, "/api/v1/reports/monthly?year=2026")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _api.GetAsync(null, "/api/v1/reports/monthly?year=2026")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>Performans (bilgi amaçlı eşik): 50.000 fatura kalemi içinde birim fiyat araması &lt; 1 sn.</summary>
    [Fact]
    public async Task Birim_fiyat_aramasi_50000_kalemde_bir_saniyenin_altinda()
    {
        var (token, companyId) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        var cari = await F.CariAsync(token, "Bora Yapı A.Ş.", "2222222224");

        await using (var connection = new SqlConnection(factory.ConnectionString))
        {
            await connection.OpenAsync(Ct);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 120;
            command.Parameters.AddWithValue("@company", companyId);
            command.Parameters.AddWithValue("@cari", cari);
            command.CommandText = """
                WITH n AS (SELECT TOP (500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
                INSERT INTO Invoices (Id, CariId, CompanyId, CreatedAt, Currency, Direction, DiscountTotal, ExchangeRate, GrandTotal, GrossTotal,
                    InvoiceDate, InvoiceNo, Kind, NetTotal, PayableTotal, PayableTotalTry, Source, VatTotal, WithholdingAmount)
                SELECT NEWID(), @cari, @company, SYSUTCDATETIME(), 'TRY', 'Purchase', 0, 1, 120, 100,
                    DATEADD(day, i % 365, '2025-01-01'), CONCAT('PERF-', i), 'Normal', 100, 120, 120, 'Manual', 20, 0
                FROM n;

                INSERT INTO InvoiceLines (Id, CreatedAt, Description, DiscountAmount, DiscountType, DiscountValue, GrossAmount, InvoiceId,
                    [LineNo], LineTotal, NetAmount, Quantity, SearchText, UnitCode, UnitName, UnitPrice, VatAmount, VatRate)
                SELECT NEWID(), SYSUTCDATETIME(),
                    CASE WHEN k.j % 50 = 0 THEN CONCAT(N'Çimento torba ', inv.rn) ELSE CONCAT(N'Ürün ', inv.rn, '-', k.j) END,
                    0, 'None', 0, 1, inv.Id, k.j, 1.2, 1, 1,
                    CASE WHEN k.j % 50 = 0 THEN CONCAT(N'çimento torba ', inv.rn) ELSE CONCAT(N'ürün ', inv.rn, '-', k.j) END,
                    'C62', N'Adet', 1 + (k.j % 7), 0.2, 20
                FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS rn FROM Invoices WHERE CompanyId = @company) inv
                CROSS JOIN (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS j FROM sys.all_objects) k;
                """;
            await command.ExecuteNonQueryAsync(Ct);
        }

        await GetOkAsync(token, "/api/v1/reports/unit-prices?q=%C4%B1s%C4%B1nma"); // ısınma (bağlantı, plan önbelleği)
        var stopwatch = Stopwatch.StartNew();
        var result = await GetOkAsync(token, "/api/v1/reports/unit-prices?q=%C3%87%C4%B0MENTO");
        stopwatch.Stop();

        result.GetProperty("totalCount").GetInt32().Should().Be(1000);
        TestContext.Current.TestOutputHelper?.WriteLine($"Birim fiyat araması, 50.000 kalem: {stopwatch.ElapsedMilliseconds} ms");
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1));
    }
}
