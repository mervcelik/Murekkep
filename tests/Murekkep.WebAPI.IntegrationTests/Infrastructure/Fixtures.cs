using System.Net;

namespace Murekkep.WebAPI.IntegrationTests.Infrastructure;

/// <summary>Rapor ve ana ekran testleri için veri kurma yardımcıları (API üzerinden).</summary>
public sealed class Fixtures(TestApi api)
{
    public sealed record Line(string Description, decimal Quantity, decimal UnitPrice, int VatRate, string DiscountType = "None", decimal DiscountValue = 0);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async Task<(string Token, Guid CompanyId)> CompanyAsync(string email, string taxNumber, string title)
    {
        var admin = await api.LoginAdminAsync();
        var companyId = await api.CreateCompanyAsync(admin.AccessToken, title, taxNumber);
        var (_, session) = await api.CreateReadyUserAsync(admin.AccessToken, companyId, email);
        return (session.AccessToken, companyId);
    }

    public async Task<Guid> CariAsync(string token, string title, string taxNumber)
    {
        var response = await api.PostAsync(token, "/api/v1/cariler", new { title, taxNumber });
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return (await TestApi.ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    public async Task<Guid> InvoiceAsync(string token, Guid cariId, string direction, string kind, string no, DateOnly date,
        DateOnly? due, Line[] lines, int? withholdingTenths = null)
    {
        var response = await api.PostAsync(token, "/api/v1/invoices", new
        {
            cariId, direction, kind, invoiceNo = no, invoiceDate = Iso(date), dueDate = due is { } d ? Iso(d) : null, withholdingTenths,
            lines = lines.Select(l => new
            {
                description = l.Description, quantity = l.Quantity, unitCode = "C62", unitPrice = l.UnitPrice,
                discountType = l.DiscountType, discountValue = l.DiscountValue, vatRate = l.VatRate,
            }).ToArray(),
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return (await TestApi.ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    public async Task TxAsync(string token, Guid cariId, string type, decimal amount, DateOnly date, DateOnly? due = null, string? number = null)
    {
        var body = new Dictionary<string, object?> { ["cariId"] = cariId, ["type"] = type, ["date"] = Iso(date), ["amount"] = amount };
        if (type is "Collection" or "Payment") body["paymentMethod"] = "Cash";
        if (due is { } d) body["dueDate"] = Iso(d);
        if (number is not null) body["instrument"] = type.EndsWith("Cheque", StringComparison.Ordinal) ? new { number, bankName = "Ziraat" } : new { number };
        var response = await api.PostAsync(token, "/api/v1/transactions", body);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
    }

    public static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>İş tarihi: bugün, Europe/Istanbul (API ile aynı).</summary>
    public static DateOnly Today() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Europe/Istanbul"));
}
