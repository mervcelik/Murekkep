using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// Gerçek pipeline'da hata middleware'inin ProblemDetails ürettiğini doğrular.
/// Tüm uçlar varsayılan olarak oturum ister (fallback policy); bu yüzden istekler oturumla yapılır.
/// </summary>
public sealed class ErrorHandlingTests(ApiFactory factory) : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Uygulamanın pipeline'ının sonuna hata fırlatan test uçları ekler.</summary>
    private sealed class ThrowingEndpoints : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map("/__test/conflict", a => a.Run(_ => throw new ConflictException("CARI_TAX_NUMBER_EXISTS", "Bu vergi numarasıyla bir cari zaten var.")));
            app.Map("/__test/crash", a => a.Run(_ => throw new InvalidOperationException("iç ayrıntı")));
        };
    }

    private async Task<HttpClient> CreateClientAsync()
    {
        var host = factory.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddSingleton<IStartupFilter, ThrowingEndpoints>()));
        var api = new TestApi(host);
        var session = await api.LoginAdminAsync();
        return api.Client(session.AccessToken);
    }

    [Fact]
    public async Task Is_hatasi_ProblemDetails_ve_errorCode_ile_doner()
    {
        using var client = await CreateClientAsync();

        var response = await client.GetAsync(new Uri("/__test/conflict", UriKind.Relative), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        body.GetProperty("errorCode").GetString().Should().Be("CARI_TAX_NUMBER_EXISTS");
        body.GetProperty("detail").GetString().Should().Be("Bu vergi numarasıyla bir cari zaten var.");
    }

    [Fact]
    public async Task Beklenmeyen_hata_500_ve_genel_mesajla_doner()
    {
        using var client = await CreateClientAsync();

        var response = await client.GetAsync(new Uri("/__test/crash", UriKind.Relative), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        var text = await response.Content.ReadAsStringAsync(Ct);
        text.Should().Contain("INTERNAL_ERROR").And.NotContain("iç ayrıntı");
    }

    [Fact]
    public async Task Tanimsiz_api_adresi_oturumla_404_doner()
    {
        var api = new TestApi(factory);
        var session = await api.LoginAdminAsync();
        using var client = api.Client(session.AccessToken);

        var response = await client.GetAsync(new Uri("/api/v1/olmayan", UriKind.Relative), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Tanimsiz_api_adresi_oturumsuz_401_doner_ve_uc_varligini_aciga_vurmaz()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/v1/olmayan", UriKind.Relative), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
