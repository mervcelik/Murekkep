using System.Net;
using System.Net.Http.Json;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>Faz 1: giriş, ilk girişte şifre değiştirme, refresh rotasyonu, çıkış, çoklu cihaz.</summary>
public sealed class AuthFlowTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Admin_sirket_olusturur_kullanici_ekler_kullanici_giris_yapabilir()
    {
        var admin = await _api.LoginAdminAsync();
        admin.User.GetProperty("role").GetString().Should().Be("SystemAdmin");
        admin.User.GetProperty("company").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);

        var companyId = await _api.CreateCompanyAsync(admin.AccessToken);
        await _api.CreateUserAsync(admin.AccessToken, companyId, "ayse@firma.com");

        var user = await _api.LoginAsync("AYSE@firma.com", TestApi.DefaultPassword);
        user.User.GetProperty("role").GetString().Should().Be("CompanyUser");
        user.User.GetProperty("mustChangePassword").GetBoolean().Should().BeTrue();
        user.User.GetProperty("company").GetProperty("id").GetGuid().Should().Be(companyId);

        // Aynı e-postayla ikinci kullanıcı (başka şirkette de olsa) 409.
        var otherCompany = await _api.CreateCompanyAsync(admin.AccessToken, "Diğer Ltd.", "10000000146");
        var duplicate = await _api.PostAsync(admin.AccessToken, $"/api/v1/admin/companies/{otherCompany}/users",
            new { fullName = "Başka", email = "Ayse@Firma.com", temporaryPassword = TestApi.DefaultPassword });
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TestApi.ErrorCodeAsync(duplicate)).Should().Be("USER_EMAIL_EXISTS");
    }

    [Fact]
    public async Task Ilk_giriste_sifre_degistirmeden_sirket_uclari_kapali()
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken);
        await _api.CreateUserAsync(admin.AccessToken, companyId, "ali@firma.com");
        var first = await _api.LoginAsync("ali@firma.com", TestApi.DefaultPassword);

        var blocked = await _api.GetAsync(first.AccessToken, "/api/v1/company");
        blocked.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await TestApi.ErrorCodeAsync(blocked)).Should().Be("PASSWORD_CHANGE_REQUIRED");
        (await _api.GetAsync(first.AccessToken, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);

        // Zayıf yeni şifre ve yanlış mevcut şifre doğrulama hatası verir.
        var weak = await _api.PostAsync(first.AccessToken, "/api/v1/auth/change-password",
            new { currentPassword = TestApi.DefaultPassword, newPassword = "kisa" });
        weak.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var wrong = await _api.PostAsync(first.AccessToken, "/api/v1/auth/change-password",
            new { currentPassword = "Yanlis1234", newPassword = TestApi.NewPassword });
        wrong.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ReadJsonAsync(wrong)).GetProperty("errors").TryGetProperty("currentPassword", out _).Should().BeTrue();

        var changed = await _api.PostAsync(first.AccessToken, "/api/v1/auth/change-password",
            new { currentPassword = TestApi.DefaultPassword, newPassword = TestApi.NewPassword });
        changed.StatusCode.Should().Be(HttpStatusCode.OK);
        var session = await TestApi.ReadSessionAsync(changed);
        session.User.GetProperty("mustChangePassword").GetBoolean().Should().BeFalse();

        (await _api.GetAsync(session.AccessToken, "/api/v1/company")).StatusCode.Should().Be(HttpStatusCode.OK);
        // Şifre değişince eski oturum düşer.
        (await _api.GetAsync(first.AccessToken, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _api.RefreshRawAsync(first.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        // Eski şifre artık geçmez.
        (await _api.LoginRawAsync("ali@firma.com", TestApi.DefaultPassword)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Giris_refresh_logout_akisi_ve_tekrar_kullanim_tespiti()
    {
        var admin = await _api.LoginAdminAsync();

        var rotated = await _api.RefreshAsync(admin.RefreshToken!);
        rotated.RefreshToken.Should().NotBe(admin.RefreshToken);
        (await _api.GetAsync(rotated.AccessToken, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);

        // Kullanılmış token tekrar gelirse: 401 ve tüm aile iptal (yenisi de geçersiz).
        var reuse = await _api.RefreshRawAsync(admin.RefreshToken);
        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await TestApi.ErrorCodeAsync(reuse)).Should().Be("REFRESH_TOKEN_REUSED");
        (await _api.RefreshRawAsync(rotated.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Yeni giriş → çıkış → refresh geçersiz.
        var again = await _api.LoginAdminAsync();
        (await _api.PostAsync(null, "/api/v1/auth/logout", new { refreshToken = again.RefreshToken }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _api.RefreshRawAsync(again.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Yanlis_sifre_ve_kayitsiz_eposta_ayni_hatayi_verir()
    {
        var wrongPassword = await _api.LoginRawAsync(ApiFactory.AdminEmail, "Yanlis1234");
        var unknownEmail = await _api.LoginRawAsync("yok@murekkep.test", "Yanlis1234");

        wrongPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        unknownEmail.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await TestApi.ErrorCodeAsync(wrongPassword)).Should().Be("INVALID_CREDENTIALS");
        (await TestApi.ErrorCodeAsync(unknownEmail)).Should().Be("INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task Ayni_kullanici_iki_cihazdan_ayni_anda_calisabilir()
    {
        var phone = await _api.LoginAdminAsync();
        var laptop = await _api.LoginAdminAsync();

        (await _api.GetAsync(phone.AccessToken, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _api.GetAsync(laptop.AccessToken, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);

        var phone2 = await _api.RefreshAsync(phone.RefreshToken!);
        var laptop2 = await _api.RefreshAsync(laptop.RefreshToken!);
        (await _api.GetAsync(phone2.AccessToken, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _api.GetAsync(laptop2.AccessToken, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);

        // Bir cihazdan çıkış diğerini etkilemez.
        await _api.PostAsync(null, "/api/v1/auth/logout", new { refreshToken = phone2.RefreshToken });
        (await _api.RefreshRawAsync(laptop2.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Web_istemcisinde_refresh_token_guvenli_cookiede_tasinir()
    {
        var login = await _api.LoginRawAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword, mobile: false);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        (await TestApi.ReadJsonAsync(login)).GetProperty("refreshToken").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);

        var setCookie = login.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("murekkep_rt=", StringComparison.Ordinal));
        setCookie.Should().ContainEquivalentOf("httponly").And.ContainEquivalentOf("secure")
            .And.ContainEquivalentOf("samesite=strict").And.ContainEquivalentOf("path=/api/v1/auth");
        var cookie = setCookie.Split(';')[0];

        using var client = _api.Client(mobile: false);

        // CSRF: özel başlık olmadan cookie ile yenileme reddedilir.
        using (var noHeader = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh"))
        {
            noHeader.Headers.Add("Cookie", cookie);
            noHeader.Content = JsonContent.Create(new { });
            var response = await client.SendAsync(noHeader, Ct);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await TestApi.ErrorCodeAsync(response)).Should().Be("CSRF_HEADER_REQUIRED");
        }

        using var refresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        refresh.Headers.Add("Cookie", cookie);
        refresh.Headers.Add("X-Requested-With", "XMLHttpRequest");
        refresh.Content = JsonContent.Create(new { });
        var refreshed = await client.SendAsync(refresh, Ct);
        refreshed.StatusCode.Should().Be(HttpStatusCode.OK);
        var newCookie = refreshed.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        newCookie.Should().NotBe(cookie);

        using var logout = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logout.Headers.Add("Cookie", newCookie);
        logout.Headers.Add("X-Requested-With", "XMLHttpRequest");
        logout.Content = JsonContent.Create(new { });
        var loggedOut = await client.SendAsync(logout, Ct);
        loggedOut.StatusCode.Should().Be(HttpStatusCode.NoContent);
        loggedOut.Headers.GetValues("Set-Cookie").Single().Should().Contain("murekkep_rt=;").And.ContainEquivalentOf("expires=Thu, 01 Jan 1970");
    }
}
