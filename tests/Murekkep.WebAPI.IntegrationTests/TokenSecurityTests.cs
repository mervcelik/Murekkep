using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>02-MIMARI.md §3 token güvenliği: süre, imza, algoritma, anında iptal, rate limit.</summary>
public sealed class TokenSecurityTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>Geçerli bir oturumun claim'leriyle, istenen anahtar/süreyle elle token üretir.</summary>
    private static string ForgeToken(Session session, string key, DateTime expires, bool sign = true)
    {
        var real = new JsonWebToken(session.AccessToken);
        var claims = real.Claims.Where(c => c.Type is "sub" or "role" or "sstamp" or "cid").ToList();
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = ApiFactory.TokenIssuer,
            Audience = ApiFactory.TokenAudience,
            Subject = new ClaimsIdentity(claims),
            NotBefore = expires.AddMinutes(-20),
            IssuedAt = expires.AddMinutes(-20),
            Expires = expires,
            SigningCredentials = sign ? new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256) : null,
        };
        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(descriptor);
    }

    [Fact]
    public async Task Token_olmadan_401()
    {
        var response = await _api.GetAsync(null, "/api/v1/auth/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await TestApi.ErrorCodeAsync(response)).Should().Be("UNAUTHORIZED");
    }

    [Fact]
    public async Task Suresi_dolmus_access_token_401_TOKEN_EXPIRED()
    {
        var admin = await _api.LoginAdminAsync();
        var expired = ForgeToken(admin, ApiFactory.TokenKey, DateTime.UtcNow.AddMinutes(-2));

        var response = await _api.GetAsync(expired, "/api/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await TestApi.ErrorCodeAsync(response)).Should().Be("TOKEN_EXPIRED");
    }

    [Fact]
    public async Task Elle_uretilen_gecerli_token_kabul_edilir_kontrol_testi()
    {
        var admin = await _api.LoginAdminAsync();
        var valid = ForgeToken(admin, ApiFactory.TokenKey, DateTime.UtcNow.AddMinutes(5));

        (await _api.GetAsync(valid, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Yanlis_anahtarla_imzalanmis_token_401()
    {
        var admin = await _api.LoginAdminAsync();
        var forged = ForgeToken(admin, "baska-bir-gizli-anahtar-0123456789-abcdef", DateTime.UtcNow.AddMinutes(5));

        (await _api.GetAsync(forged, "/api/v1/admin/companies")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Alg_none_token_401()
    {
        var admin = await _api.LoginAdminAsync();
        var unsigned = ForgeToken(admin, ApiFactory.TokenKey, DateTime.UtcNow.AddMinutes(5), sign: false);
        new JsonWebToken(unsigned).Alg.Should().Be("none");

        (await _api.GetAsync(unsigned, "/api/v1/admin/companies")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Imzasi_bozulmus_token_401()
    {
        var admin = await _api.LoginAdminAsync();
        var parts = admin.AccessToken.Split('.');
        var tampered = $"{parts[0]}.{parts[1]}.{parts[2][..^4]}AAAA";

        (await _api.GetAsync(tampered, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Pasiflestirilen_kullanicinin_mevcut_tokeni_bir_sonraki_istekte_401()
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken);
        var (userId, user) = await _api.CreateReadyUserAsync(admin.AccessToken, companyId, "veli@firma.com");
        (await _api.GetAsync(user.AccessToken, "/api/v1/company")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await _api.PostAsync(admin.AccessToken, $"/api/v1/admin/users/{userId}/deactivate")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var response = await _api.GetAsync(user.AccessToken, "/api/v1/company");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await TestApi.ErrorCodeAsync(response)).Should().Be("SESSION_INVALID");
        (await _api.RefreshRawAsync(user.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var login = await _api.LoginRawAsync("veli@firma.com", TestApi.NewPassword);
        login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await TestApi.ErrorCodeAsync(login)).Should().Be("USER_INACTIVE");

        // Tekrar aktifleştirilince giriş yapabilir.
        (await _api.PostAsync(admin.AccessToken, $"/api/v1/admin/users/{userId}/activate")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _api.LoginRawAsync("veli@firma.com", TestApi.NewPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Pasif_sirketin_kullanicilari_giris_yapamaz_ve_oturumlari_duser()
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken);
        var (_, user) = await _api.CreateReadyUserAsync(admin.AccessToken, companyId, "zeynep@firma.com");

        (await _api.PostAsync(admin.AccessToken, $"/api/v1/admin/companies/{companyId}/deactivate")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await _api.GetAsync(user.AccessToken, "/api/v1/company")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _api.RefreshRawAsync(user.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var login = await _api.LoginRawAsync("zeynep@firma.com", TestApi.NewPassword);
        login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await TestApi.ErrorCodeAsync(login)).Should().Be("COMPANY_INACTIVE");

        // Pasif şirkete kullanıcı eklenemez.
        var add = await _api.PostAsync(admin.AccessToken, $"/api/v1/admin/companies/{companyId}/users",
            new { fullName = "Yeni", email = "yeni@firma.com", temporaryPassword = TestApi.DefaultPassword });
        add.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _api.PostAsync(admin.AccessToken, $"/api/v1/admin/companies/{companyId}/activate")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _api.LoginRawAsync("zeynep@firma.com", TestApi.NewPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_sifre_sifirlamasi_kullanicinin_tum_oturumlarini_dusurur()
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken);
        var (userId, first) = await _api.CreateReadyUserAsync(admin.AccessToken, companyId, "can@firma.com");
        var second = await _api.LoginAsync("can@firma.com", TestApi.NewPassword);

        var reset = await _api.PostAsync(admin.AccessToken, $"/api/v1/admin/users/{userId}/reset-password",
            new { temporaryPassword = "BaskaGecici9" });
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);

        foreach (var session in new[] { first, second })
        {
            (await _api.GetAsync(session.AccessToken, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await _api.RefreshRawAsync(session.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        var relogin = await _api.LoginAsync("can@firma.com", "BaskaGecici9");
        relogin.User.GetProperty("mustChangePassword").GetBoolean().Should().BeTrue("admin sıfırlamasından sonra da şifre değiştirmek zorunlu (K-051)");
    }

    [Fact]
    public async Task Login_hiz_siniri_asilinca_429()
    {
        await using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:Auth:PerEmailPermitLimit", "3"));
        var api = new TestApi(limited);

        for (var i = 0; i < 3; i++)
            (await api.LoginRawAsync("hedef@firma.com", "Yanlis1234")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var blocked = await api.LoginRawAsync("HEDEF@firma.com", "Yanlis1234");
        blocked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await TestApi.ErrorCodeAsync(blocked)).Should().Be("TOO_MANY_REQUESTS");
        blocked.Headers.RetryAfter.Should().NotBeNull();

        // Hesap kilitlenmez (K-052): başka e-posta etkilenmez.
        (await api.LoginRawAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
