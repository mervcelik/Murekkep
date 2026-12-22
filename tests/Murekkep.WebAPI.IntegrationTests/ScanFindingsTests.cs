using System.Net;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>Güvenlik taramasında (Faz 10, OWASP ZAP) bulunan ve 500 dönen durumlar.</summary>
public sealed class ScanFindingsTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);
    private readonly Fixtures _fx = new(new TestApi(factory));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static object Invoice(Guid cariId, string no, decimal quantity = 1, decimal unitPrice = 10) => new
    {
        cariId, direction = "Sales", kind = "Normal", invoiceNo = no, invoiceDate = "2026-05-01",
        lines = new[] { new { description = "Kalem", quantity, unitCode = "C62", unitPrice, discountType = "None", discountValue = 0, vatRate = 20 } },
    };

    [Fact]
    public async Task Ayni_anda_ayni_numarayla_gelen_faturalardan_biri_kaydolur_digerleri_409()
    {
        var (token, _) = await _fx.CompanyAsync("a@a.com", "1234567890", "A Ticaret");
        var cari = await _fx.CariAsync(token, "Cari", "1111111114");

        // Yarış her turda oluşmayabilir; birkaç tur denenir.
        for (var round = 0; round < 5; round++)
        {
            var responses = await Task.WhenAll(Enumerable.Range(0, 10)
                .Select(_ => _api.PostAsync(token, "/api/v1/invoices", Invoice(cari, $"YARIS-{round}"))));

            responses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
            foreach (var response in responses.Where(r => r.StatusCode != HttpStatusCode.Created))
            {
                response.StatusCode.Should().Be(HttpStatusCode.Conflict, await response.Content.ReadAsStringAsync(Ct));
                (await TestApi.ReadJsonAsync(response)).GetProperty("errorCode").GetString().Should().Be("INVOICE_NO_EXISTS");
            }
        }
    }

    [Fact]
    public async Task Sutuna_sigmayacak_kalem_tutari_400_doner()
    {
        var (token, _) = await _fx.CompanyAsync("a@a.com", "1234567890", "A Ticaret");
        var cari = await _fx.CariAsync(token, "Cari", "1111111114");

        var response = await _api.PostAsync(token, "/api/v1/invoices", Invoice(cari, "BUYUK", 999_999_999_999m, 999_999_999_999m));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).Should().Contain("Kalem tutarı çok büyük.");
    }

    [Theory]
    [InlineData("\uFFFDrnek Ltd.")]
    [InlineData("Örnek 北京 😀 Ltd.")]
    public async Task Fontta_olmayan_karakter_ekstre_pdfini_engellemez(string title)
    {
        var (token, _) = await _fx.CompanyAsync("a@a.com", "1234567890", "A Ticaret");
        var cari = await _fx.CariAsync(token, title, "1111111114");

        var response = await _api.GetAsync(token, $"/api/v1/cariler/{cari}/statement?year=2026&format=pdf");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsByteArrayAsync(Ct)).AsSpan(0, 5).SequenceEqual("%PDF-"u8).Should().BeTrue();
    }
}
