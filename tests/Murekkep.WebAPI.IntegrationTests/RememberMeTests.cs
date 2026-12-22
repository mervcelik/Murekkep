using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Domain.Entities;
using Murekkep.Persistence.Contexts;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>
/// "Beni hatırla" (K-063): işaretsiz → oturum çerezi + en fazla 12 saat (rotasyonla uzamaz);
/// işaretli → kalıcı cookie, 14 gün kayan; mobil her zaman kalıcı; şifre değişince oturum türü korunur.
/// </summary>
public sealed class RememberMeTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<HttpResponseMessage> WebLoginAsync(string email, string password, bool? rememberMe)
    {
        using var client = _api.Client(mobile: false);
        object body = rememberMe is null ? new { email, password } : new { email, password, rememberMe };
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", body, Ct);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return response;
    }

    private static string RefreshCookieHeader(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("murekkep_rt=", StringComparison.Ordinal));

    private async Task<HttpResponseMessage> WebRefreshAsync(string cookie)
    {
        using var client = _api.Client(mobile: false);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        request.Content = JsonContent.Create(new { });
        var response = await client.SendAsync(request, Ct);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return response;
    }

    private async Task<List<RefreshToken>> TokensAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.RefreshTokens.IgnoreQueryFilters().AsNoTracking().OrderBy(t => t.CreatedAt).ToListAsync(Ct);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(null)] // verilmezse işaretsiz sayılır
    public async Task Isaretsiz_giris_oturum_cerezi_ve_12_saat_rotasyonla_uzamaz(bool? rememberMe)
    {
        var login = await WebLoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword, rememberMe);
        var setCookie = RefreshCookieHeader(login);
        setCookie.Should().NotContainEquivalentOf("expires=").And.NotContainEquivalentOf("max-age");

        var first = (await TokensAsync()).Single();
        first.IsPersistent.Should().BeFalse();
        first.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddHours(12), TimeSpan.FromMinutes(1));

        var refreshed = await WebRefreshAsync(setCookie.Split(';')[0]);
        RefreshCookieHeader(refreshed).Should().NotContainEquivalentOf("expires=");

        var second = (await TokensAsync()).Last();
        second.Id.Should().NotBe(first.Id);
        second.IsPersistent.Should().BeFalse();
        second.ExpiresAt.Should().BeCloseTo(first.ExpiresAt, TimeSpan.FromMilliseconds(10), "işaretsiz oturumun bitişi sabittir");
    }

    [Fact]
    public async Task Isaretli_giris_kalici_cookie_ve_14_gun_kayan()
    {
        var login = await WebLoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword, rememberMe: true);
        var setCookie = RefreshCookieHeader(login);
        setCookie.Should().ContainEquivalentOf("expires=");

        var first = (await TokensAsync()).Single();
        first.IsPersistent.Should().BeTrue();
        first.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddDays(14), TimeSpan.FromMinutes(1));

        var refreshed = await WebRefreshAsync(setCookie.Split(';')[0]);
        RefreshCookieHeader(refreshed).Should().ContainEquivalentOf("expires=");
        var second = (await TokensAsync()).Last();
        second.IsPersistent.Should().BeTrue();
        second.ExpiresAt.Should().BeOnOrAfter(first.ExpiresAt);
    }

    [Fact]
    public async Task Mobil_istemci_isaretsiz_de_olsa_kalici_oturum_alir()
    {
        var session = await _api.LoginAdminAsync(); // rememberMe gönderilmiyor
        var token = (await TokensAsync()).Single();
        token.IsPersistent.Should().BeTrue();
        token.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddDays(14), TimeSpan.FromMinutes(1));
        session.RefreshToken.Should().NotBeNullOrEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Sifre_degisince_yeni_oturum_mevcut_oturum_turunu_korur(bool rememberMe)
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken);
        await _api.CreateUserAsync(admin.AccessToken, companyId, "ayse@firma.com");

        var login = await WebLoginAsync("ayse@firma.com", TestApi.DefaultPassword, rememberMe);
        var session = await TestApi.ReadSessionAsync(login);

        using var client = _api.Client(session.AccessToken, mobile: false);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/change-password");
        request.Headers.Add("Cookie", RefreshCookieHeader(login).Split(';')[0]);
        request.Content = JsonContent.Create(new { currentPassword = TestApi.DefaultPassword, newPassword = TestApi.NewPassword });
        var changed = await client.SendAsync(request, Ct);
        changed.StatusCode.Should().Be(HttpStatusCode.OK, await changed.Content.ReadAsStringAsync(Ct));

        var cookie = RefreshCookieHeader(changed);
        if (rememberMe) cookie.Should().ContainEquivalentOf("expires=");
        else cookie.Should().NotContainEquivalentOf("expires=");
        (await TokensAsync()).Last().IsPersistent.Should().Be(rememberMe);
    }
}
