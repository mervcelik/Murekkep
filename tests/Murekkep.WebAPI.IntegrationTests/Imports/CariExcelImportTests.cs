using System.Net;
using System.Text.Json;
using ClosedXML.Excel;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests.Imports;

/// <summary>Faz 8: Excel ile cari aktarımı (01-PROJE-TANIMI.md §10.2, K-076, K-077).</summary>
public sealed class CariExcelImportTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);
    private Fixtures F => new(_api);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    internal static byte[] Workbook(string[] headers, params object?[][] rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Cariler");
        for (var c = 0; c < headers.Length; c++) sheet.Cell(1, c + 1).Value = headers[c];
        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < rows[r].Length; c++)
                sheet.Cell(r + 2, c + 1).Value = rows[r][c] switch
                {
                    null => Blank.Value,
                    double d => d,
                    _ => rows[r][c]!.ToString(),
                };
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private Task<HttpResponseMessage> PreviewRawAsync(string token, byte[] content, string fileName = "cariler.xlsx") =>
        _api.PostFileAsync(token, "/api/v1/imports/cari-excel/preview", content, fileName,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

    private async Task<int> CariCountAsync(string token) =>
        (await TestApi.ReadJsonAsync(await _api.GetAsync(token, "/api/v1/cariler"))).GetProperty("totalCount").GetInt32();

    private static Dictionary<string, string[]> Errors(JsonElement row) =>
        row.GetProperty("errors").EnumerateArray()
            .GroupBy(e => e.GetProperty("field").GetString()!)
            .ToDictionary(g => g.Key, g => g.Select(e => e.GetProperty("message").GetString()!).ToArray());

    [Fact]
    public async Task Sablon_indirilir_ve_basliklari_yuklemede_taninir()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        var template = await _api.GetAsync(token, "/api/v1/imports/cari-excel/template");
        template.StatusCode.Should().Be(HttpStatusCode.OK);
        template.Content.Headers.ContentDisposition!.FileNameStar.Should().Be("Cari-Aktarim-Sablonu.xlsx");

        var bytes = await template.Content.ReadAsByteArrayAsync(Ct);
        using (var workbook = new XLWorkbook(new MemoryStream(bytes)))
        {
            var sheet = workbook.Worksheet("Cariler");
            sheet.Cell(1, 1).GetString().Should().Be("Ünvan *");
            sheet.Cell(1, 2).GetString().Should().Be("Vergi No / TCKN *");
            sheet.Cell(2, 2).Style.NumberFormat.Format.Should().Be("@");
            workbook.Worksheets.Select(w => w.Name).Should().Contain("Açıklama");

            // Kullanıcı şablonu doldurur.
            sheet.Cell(2, 1).Value = "Deniz Gıda Ltd.";
            sheet.Cell(2, 2).Value = "1111111114";
            using var filled = new MemoryStream();
            workbook.SaveAs(filled);
            bytes = filled.ToArray();
        }

        var preview = await PreviewRawAsync(token, bytes);
        preview.StatusCode.Should().Be(HttpStatusCode.OK, await preview.Content.ReadAsStringAsync(Ct));
        var json = await TestApi.ReadJsonAsync(preview);
        json.GetProperty("rows").GetArrayLength().Should().Be(1);
        json.GetProperty("errorRowCount").GetInt32().Should().Be(0);
        json.GetProperty("maxRows").GetInt32().Should().Be(2000);
    }

    [Fact]
    public async Task Onizleme_hatalari_satir_bazinda_isaretler_ve_hicbir_sey_kaydetmez()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        await F.CariAsync(token, "Mevcut Cari", "3333333339");

        // Sütun sırası şablondan farklı, başlıklar eş anlamlı yazılmış.
        var content = Workbook(["VKN", "Firma Adı", "E-posta", "Şehir"],
            ["1111111114", "Deniz Gıda", "info@deniz.example", "İzmir"],
            [null, null, null, null],
            ["2222222224", "Bora Yapı", "bozuk-eposta", null],
            ["1111111114", "Deniz Gıda (tekrar)", null, null],
            ["3333333339", "Var Olan", null, null],
            ["12345", "", null, null],
            [123456789d, "Sayı Olarak VKN", null, null]);

        var response = await PreviewRawAsync(token, content);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        var json = await TestApi.ReadJsonAsync(response);
        var rows = json.GetProperty("rows").EnumerateArray().ToList();

        rows.Select(r => r.GetProperty("rowNo").GetInt32()).Should().Equal(2, 4, 5, 6, 7, 8);
        rows[0].GetProperty("values").GetProperty("title").GetString().Should().Be("Deniz Gıda");
        rows[0].GetProperty("values").GetProperty("city").GetString().Should().Be("İzmir");
        Errors(rows[0])["taxNumber"].Should().ContainSingle().Which.Should().Contain("birden fazla");
        Errors(rows[1]).Keys.Should().Equal("email");
        Errors(rows[2])["taxNumber"].Should().ContainSingle().Which.Should().Contain("birden fazla");
        Errors(rows[3])["taxNumber"].Should().ContainSingle().Which.Should().Contain("Mevcut Cari");
        Errors(rows[4]).Keys.Should().BeEquivalentTo(["title", "taxNumber"]);
        rows[5].GetProperty("values").GetProperty("taxNumber").GetString().Should().Be("0123456789", "baştaki sıfır geri eklenir");
        Errors(rows[5]).Should().BeEmpty("0123456789 geçerli bir VKN");
        json.GetProperty("errorRowCount").GetInt32().Should().Be(5);

        (await CariCountAsync(token)).Should().Be(1);
    }

    [Fact]
    public async Task Kayit_hepsi_ya_da_hicbiri()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        object Row(string title, string taxNumber) => new { title, taxNumber, email = (string?)null };

        var invalid = await _api.PostAsync(token, "/api/v1/imports/cari-excel/commit",
            new { rows = new[] { Row("Deniz Gıda", "1111111114"), Row("Bora Yapı", "999"), Row("Ece", "1111111114") } });

        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await TestApi.ReadJsonAsync(invalid)).GetProperty("errors");
        errors.TryGetProperty("rows[1].taxNumber", out _).Should().BeTrue();
        errors.TryGetProperty("rows[2].taxNumber", out _).Should().BeTrue("dosya içi tekrar");
        (await CariCountAsync(token)).Should().Be(0);

        var valid = await _api.PostAsync(token, "/api/v1/imports/cari-excel/commit",
            new { rows = new[] { Row("Deniz Gıda", "1111111114"), Row("Bora Yapı", "2222222224"), Row("Ali Veli", "10000000146") } });
        valid.StatusCode.Should().Be(HttpStatusCode.OK, await valid.Content.ReadAsStringAsync(Ct));
        (await TestApi.ReadJsonAsync(valid)).GetProperty("created").GetInt32().Should().Be(3);
        (await CariCountAsync(token)).Should().Be(3);

        // Aynı liste tekrar gönderilirse veritabanındaki tekrar yakalanır.
        var again = await _api.PostAsync(token, "/api/v1/imports/cari-excel/commit",
            new { rows = new[] { Row("Yeni Cari", "3333333339"), Row("Deniz Gıda", "1111111114") } });
        again.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CariCountAsync(token)).Should().Be(3);
    }

    [Fact]
    public async Task Satir_siniri_2000()
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        var rows = Enumerable.Range(1, 2001).Select(i => new object?[] { $"Cari {i}", "1111111114" }).ToArray();

        var preview = await PreviewRawAsync(token, Workbook(["Ünvan", "Vergi No"], rows));
        preview.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ErrorCodeAsync(preview)).Should().Be("CARI_EXCEL_TOO_MANY_ROWS");

        var commit = await _api.PostAsync(token, "/api/v1/imports/cari-excel/commit",
            new { rows = rows.Select(r => new { title = r[0], taxNumber = r[1] }).ToArray() });
        commit.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("eksik-baslik", "CARI_EXCEL_HEADER_MISSING")]
    [InlineData("bos", "CARI_EXCEL_EMPTY")]
    [InlineData("bozuk", "CARI_EXCEL_INVALID")]
    [InlineData("uzanti", "CARI_EXCEL_INVALID")]
    public async Task Gecersiz_dosyalar(string kind, string errorCode)
    {
        var (token, _) = await F.CompanyAsync("ayse@firma.com", "1234567890", "Örnek Ticaret A.Ş.");
        var (content, name) = kind switch
        {
            "eksik-baslik" => (Workbook(["Ünvan", "Telefon"], ["Deniz", "0212"]), "cariler.xlsx"),
            "bos" => (Workbook(["Ünvan", "Vergi No"]), "cariler.xlsx"),
            "bozuk" => ("bu bir excel değil"u8.ToArray(), "cariler.xlsx"),
            _ => (Workbook(["Ünvan", "Vergi No"], ["Deniz", "1111111114"]), "cariler.csv"),
        };

        var response = await PreviewRawAsync(token, content, name);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ErrorCodeAsync(response)).Should().Be(errorCode);
    }

    [Fact]
    public async Task Kiraci_izolasyonu_ve_admin_yasagi()
    {
        var (tokenA, _) = await F.CompanyAsync("a@firma.com", "1234567890", "A Şirketi");
        var (tokenB, _) = await F.CompanyAsync("b@firma.com", "2222222224", "B Şirketi");
        await F.CariAsync(tokenA, "A'nın carisi", "1111111114");

        // B şirketinde aynı vergi numarası serbesttir (A'nın carisi görünmez).
        var preview = await TestApi.ReadJsonAsync(await PreviewRawAsync(tokenB, Workbook(["Ünvan", "Vergi No"], ["Deniz", "1111111114"])));
        preview.GetProperty("errorRowCount").GetInt32().Should().Be(0);

        var admin = await _api.LoginAdminAsync();
        (await _api.GetAsync(admin.AccessToken, "/api/v1/imports/cari-excel/template")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _api.PostAsync(admin.AccessToken, "/api/v1/imports/cari-excel/commit", new { rows = Array.Empty<object>() }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
