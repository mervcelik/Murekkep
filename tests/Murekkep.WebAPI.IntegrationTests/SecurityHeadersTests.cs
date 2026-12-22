using System.Net;
using Microsoft.AspNetCore.Hosting;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>Güvenlik başlıkları ve CORS beyaz listesi (Faz 10).</summary>
public sealed class SecurityHeadersTests(ApiFactory factory)
{
    private const string AllowedOrigin = "https://app.murekkep.test";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/health", HttpStatusCode.OK)]
    [InlineData("/api/v1/auth/me", HttpStatusCode.Unauthorized)]
    [InlineData("/api/v1/yok", HttpStatusCode.Unauthorized)] // oturumsuz istekte adresin var olup olmadığı belli edilmez
    public async Task Her_yanitta_guvenlik_basliklari_var(string path, HttpStatusCode expected)
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync(new Uri(path, UriKind.Relative), Ct);

        response.StatusCode.Should().Be(expected);
        AssertHeaders(response);
    }

    [Fact]
    public async Task Hata_middlewareinin_yazdigi_yanitta_da_basliklar_var()
    {
        using var response = await new TestApi(factory).PostAsync(null, "/api/v1/auth/login", new { email = "", password = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        AssertHeaders(response);
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
    }

    [Fact]
    public async Task HSTS_https_yanitinda_gonderilir()
    {
        using var client = factory.CreateClient();
        client.BaseAddress = new Uri("https://api.murekkep.test");

        var response = await client.GetAsync(new Uri("/health", UriKind.Relative), Ct);

        response.Headers.GetValues("Strict-Transport-Security").Should().ContainSingle().Which.Should().Contain("max-age=31536000");
    }

    [Theory]
    [InlineData(AllowedOrigin, true)]
    [InlineData("https://kotu.example", false)]
    [InlineData("https://app.murekkep.test.kotu.example", false)]
    [InlineData("null", false)]
    public async Task CORS_sadece_beyaz_listedeki_kokene_izin_verir(string origin, bool allowed)
    {
        await using var app = factory.WithWebHostBuilder(b => b.UseSetting("Cors:AllowedOrigins:0", AllowedOrigin));
        using var client = app.CreateClient();
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/v1/cariler");
        preflight.Headers.Add("Origin", origin);
        preflight.Headers.Add("Access-Control-Request-Method", "PUT");
        preflight.Headers.Add("Access-Control-Request-Headers", "authorization,content-type,x-client-type,x-requested-with");

        var response = await client.SendAsync(preflight, Ct);

        if (allowed)
        {
            response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(origin);
            response.Headers.GetValues("Access-Control-Allow-Credentials").Should().Equal("true");
        }
        else
        {
            response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
        }
    }

    private static void AssertHeaders(HttpResponseMessage response)
    {
        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        response.Headers.GetValues("X-Frame-Options").Should().Equal("DENY");
        response.Headers.GetValues("Referrer-Policy").Should().Equal("no-referrer");
        response.Headers.GetValues("Content-Security-Policy").Should().ContainSingle().Which.Should().StartWith("default-src 'none'");
        response.Headers.Contains("Server").Should().BeFalse();
    }
}
