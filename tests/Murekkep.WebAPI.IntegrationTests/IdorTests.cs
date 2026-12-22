using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// Kimlik alan her şirket ucu, başka şirketin kaydı için <c>404</c> döner ve kaydı değiştirmez (Faz 10).
/// Uç listesi API'nin rota tablosuyla karşılaştırılır: yeni bir <c>{id}</c> ucu buraya eklenmezse test kalır.
/// </summary>
public sealed class IdorTests(ApiFactory factory) : IAsyncLifetime
{
    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj << /Type /Catalog >> endobj\ntrailer << /Root 1 0 R >>\n%%EOF\n");

    private readonly TestApi _api = new(factory);
    private readonly Fixtures _fx = new(new TestApi(factory));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private sealed record Owned(Guid Cari, Guid Invoice, Guid Note, Guid Transaction, Guid CarryOver, Guid Export, Guid File);

    private sealed record Call(string Method, string Route, string Url, object? Body = null, bool IsFile = false);

    private static List<Call> Calls(Owned a, Guid ownCari)
    {
        var invoice = InvoiceBody(ownCari, "IDOR-1");
        var mail = new { to = new[] { "x@musteri.test" }, subject = "Konu", body = "<p>x</p>" };
        return
        [
            new("GET", "cariler/{id:guid}", $"cariler/{a.Cari}"),
            new("PUT", "cariler/{id:guid}", $"cariler/{a.Cari}", new { title = "Ele geçirildi", taxNumber = "2222222224" }),
            new("POST", "cariler/{id:guid}/deactivate", $"cariler/{a.Cari}/deactivate"),
            new("POST", "cariler/{id:guid}/activate", $"cariler/{a.Cari}/activate"),
            new("GET", "cariler/{id:guid}/transactions", $"cariler/{a.Cari}/transactions"),
            new("GET", "cariler/{id:guid}/balance", $"cariler/{a.Cari}/balance"),
            new("GET", "cariler/{id:guid}/statement", $"cariler/{a.Cari}/statement?year=2026&format=pdf"),
            new("GET", "cariler/{id:guid}/statement/mail-draft", $"cariler/{a.Cari}/statement/mail-draft?year=2026"),
            new("POST", "cariler/{id:guid}/statement/send-mail", $"cariler/{a.Cari}/statement/send-mail",
                new { year = 2026, mail.to, mail.subject, mail.body }),
            new("DELETE", "cariler/{id:guid}", $"cariler/{a.Cari}"),
            new("GET", "transactions/{id:guid}", $"transactions/{a.Transaction}"),
            new("PUT", "transactions/{id:guid}", $"transactions/{a.Transaction}", TransactionBody(ownCari)),
            new("DELETE", "transactions/{id:guid}", $"transactions/{a.Transaction}"),
            new("DELETE", "carry-overs/{id:guid}", $"carry-overs/{a.CarryOver}"),
            new("GET", "exports/{id:guid}", $"exports/{a.Export}"),
            new("GET", "files/{id:guid}", $"files/{a.File}"),
            new("GET", "invoices/{id:guid}", $"invoices/{a.Invoice}"),
            new("PUT", "invoices/{id:guid}", $"invoices/{a.Invoice}", invoice),
            new("POST", "invoices/{id:guid}/notes", $"invoices/{a.Invoice}/notes", new { text = "sızma" }),
            new("DELETE", "invoices/{id:guid}/notes/{noteId:guid}", $"invoices/{a.Invoice}/notes/{a.Note}"),
            new("PUT", "invoices/{id:guid}/official-pdf", $"invoices/{a.Invoice}/official-pdf", IsFile: true),
            new("GET", "invoices/{id:guid}/official-pdf", $"invoices/{a.Invoice}/official-pdf"),
            new("DELETE", "invoices/{id:guid}/official-pdf", $"invoices/{a.Invoice}/official-pdf"),
            new("GET", "invoices/{id:guid}/mail-draft", $"invoices/{a.Invoice}/mail-draft"),
            new("POST", "invoices/{id:guid}/send-mail", $"invoices/{a.Invoice}/send-mail", mail),
            new("DELETE", "invoices/{id:guid}", $"invoices/{a.Invoice}"),
        ];
    }

    private static object InvoiceBody(Guid cariId, string no) => new
    {
        cariId, direction = "Sales", kind = "Normal", invoiceNo = no, invoiceDate = "2026-05-01",
        lines = new[] { new { description = "Kalem", quantity = 1, unitCode = "C62", unitPrice = 10, discountType = "None", discountValue = 0, vatRate = 20 } },
    };

    private static object TransactionBody(Guid cariId) => new { cariId, type = "DebitNote", date = "2026-05-02", amount = 5 };

    [Fact]
    public void Kimlik_alan_tum_sirket_uclari_listede()
    {
        const string prefix = "api/v{version:apiVersion}/";
        var actual = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.Parameters.Any(p => p.ParameterPolicies.Any(c => c.Content == "guid")))
            .Select(e => (Route: Raw(e.RoutePattern), Methods: e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods))
            .Where(e => !e.Route.StartsWith(prefix + "admin/", StringComparison.Ordinal)) // rol testi: AuthorizationTests
            .SelectMany(e => e.Methods.Select(m => $"{m} {e.Route[prefix.Length..]}"))
            .Distinct();

        var covered = Calls(new Owned(default, default, default, default, default, default, default), default)
            .Select(c => $"{c.Method} {c.Route}");

        covered.Should().BeEquivalentTo(actual);
    }

    private static string Raw(RoutePattern pattern) => pattern.RawText!.TrimStart('/');

    [Fact]
    public async Task Baska_sirketin_kaydi_her_ucta_404_ve_kayitlar_degismez()
    {
        var (tokenA, _) = await _fx.CompanyAsync("a@a.com", "1234567890", "A Ticaret");
        var (tokenB, _) = await _fx.CompanyAsync("b@b.com", "10000000146", "B Sanayi");
        var a = await SeedAsync(tokenA);
        var ownCari = await _fx.CariAsync(tokenB, "B'nin carisi", "1111111114");
        // Mail ayarı eksikliği 404'ten önce dönmesin.
        (await _api.PutAsync(tokenB, "/api/v1/mail/settings", new
        {
            host = factory.MailpitHost, port = factory.MailpitSmtpPortMapped, security = "None", fromAddress = "b@b.com",
        })).StatusCode.Should().Be(HttpStatusCode.OK);
        var before = await SnapshotAsync(tokenA, a);

        var wrong = new List<string>();
        foreach (var call in Calls(a, ownCari))
        {
            using var response = await SendAsync(tokenB, call);
            if (response.StatusCode != HttpStatusCode.NotFound)
                wrong.Add($"{call.Method} {call.Route} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync(Ct)}");
        }

        wrong.Should().BeEmpty();
        (await SnapshotAsync(tokenA, a)).Should().Be(before);
    }

    [Fact]
    public async Task Govdede_veya_filtrede_baska_sirketin_carisi_kullanilamaz()
    {
        var (tokenA, _) = await _fx.CompanyAsync("a@a.com", "1234567890", "A Ticaret");
        var (tokenB, _) = await _fx.CompanyAsync("b@b.com", "10000000146", "B Sanayi");
        var a = await SeedAsync(tokenA);
        var before = await SnapshotAsync(tokenA, a);

        foreach (var response in new[]
                 {
                     await _api.PostAsync(tokenB, "/api/v1/invoices", InvoiceBody(a.Cari, "IDOR-2")),
                     await _api.PostAsync(tokenB, "/api/v1/transactions", TransactionBody(a.Cari)),
                     await _api.PutAsync(tokenB, "/api/v1/carry-overs/manual", new { cariId = a.Cari, year = 2026, amount = 1, debitCredit = "Debit" }),
                 })
        {
            // Hatanın nedeni sadece cari olmalı; gövdedeki başka bir alan değil.
            var body = await response.Content.ReadAsStringAsync(Ct);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, body);
            var errors = System.Text.Json.JsonDocument.Parse(body).RootElement.GetProperty("errors");
            errors.EnumerateObject().Select(e => e.Name).Should().Equal(["cariId"], body);
        }

        foreach (var url in new[]
                 {
                     $"/api/v1/invoices?cariId={a.Cari}",
                     $"/api/v1/mail/logs?cariId={a.Cari}",
                     $"/api/v1/mail/logs?invoiceId={a.Invoice}",
                 })
        {
            var response = await _api.GetAsync(tokenB, url);
            response.StatusCode.Should().Be(HttpStatusCode.OK, url);
            (await TestApi.ReadJsonAsync(response)).GetProperty("totalCount").GetInt32().Should().Be(0, url);
        }

        (await SnapshotAsync(tokenA, a)).Should().Be(before);
    }

    private async Task<Owned> SeedAsync(string token)
    {
        var cari = await _fx.CariAsync(token, "A'nın carisi", "1111111114");
        var invoice = await _fx.InvoiceAsync(token, cari, "Sales", "Normal", "A-1", new DateOnly(2026, 3, 1), null,
            [new Fixtures.Line("Danışmanlık", 1, 1000, 20)]);
        (await _api.PutFileAsync(token, $"/api/v1/invoices/{invoice}/official-pdf", Pdf, "a.pdf")).StatusCode.Should().Be(HttpStatusCode.OK);
        await OkAsync(await _api.PostAsync(token, $"/api/v1/invoices/{invoice}/notes", new { text = "A notu" }));
        var note = (await OkAsync(await _api.GetAsync(token, $"/api/v1/invoices/{invoice}"))).GetProperty("notes")[0].GetProperty("id").GetGuid();
        var transaction = (await OkAsync(await _api.PostAsync(token, "/api/v1/transactions", TransactionBody(cari)))).GetProperty("id").GetGuid();
        await OkAsync(await _api.PutAsync(token, "/api/v1/carry-overs/manual", new { cariId = cari, year = 2026, amount = 100, debitCredit = "Debit" }));
        var carryOver = (await OkAsync(await _api.GetAsync(token, "/api/v1/carry-overs?year=2026"))).GetProperty("items")[0].GetProperty("id").GetGuid();
        var export = (await OkAsync(await _api.PostAsync(token, "/api/v1/exports/statements-zip", new { year = 2026 }))).GetProperty("id").GetGuid();
        var file = (await OkAsync(await _api.GetAsync(token, $"/api/v1/exports/{export}"))).GetProperty("fileId").GetGuid();
        return new Owned(cari, invoice, note, transaction, carryOver, export, file);
    }

    /// <summary>Sahibinin gördüğü hal; aynı zamanda adreslerin sahibi için çalıştığını (404 olmadığını) doğrular.</summary>
    private async Task<string> SnapshotAsync(string token, Owned a)
    {
        var parts = new StringBuilder();
        foreach (var url in new[]
                 {
                     $"cariler/{a.Cari}", $"cariler/{a.Cari}/transactions", $"cariler/{a.Cari}/balance", $"transactions/{a.Transaction}",
                     $"invoices/{a.Invoice}", $"invoices/{a.Invoice}/official-pdf", $"exports/{a.Export}", "carry-overs?year=2026",
                     "mail/logs",
                 })
        {
            using var response = await _api.GetAsync(token, "/api/v1/" + url);
            response.StatusCode.Should().Be(HttpStatusCode.OK, url);
            parts.AppendLine(await response.Content.ReadAsStringAsync(Ct));
        }

        using var file = await _api.GetAsync(token, $"/api/v1/files/{a.File}");
        file.StatusCode.Should().Be(HttpStatusCode.OK);
        return parts.ToString();
    }

    private static async Task<System.Text.Json.JsonElement> OkAsync(HttpResponseMessage response)
    {
        response.IsSuccessStatusCode.Should().BeTrue(await response.Content.ReadAsStringAsync(Ct));
        return await TestApi.ReadJsonAsync(response);
    }

    private async Task<HttpResponseMessage> SendAsync(string token, Call call)
    {
        var url = "/api/v1/" + call.Url;
        if (call.IsFile) return await _api.PutFileAsync(token, url, Pdf, "b.pdf");
        using var client = _api.Client(token);
        using var request = new HttpRequestMessage(new HttpMethod(call.Method), url);
        if (call.Body is not null) request.Content = JsonContent.Create(call.Body);
        return await client.SendAsync(request, Ct);
    }
}
