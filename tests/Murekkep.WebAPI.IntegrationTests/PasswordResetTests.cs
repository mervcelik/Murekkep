using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>Şifremi unuttum: mail Mailpit'e düşer, token tek kullanımlık ve 30 dk geçerli.</summary>
public sealed partial class PasswordResetTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [GeneratedRegex(@"/sifre-sifirla\?token=([A-Za-z0-9_\-%]+)")]
    private static partial Regex ResetLink();

    private static string ExtractToken(Mailpit.Message message)
    {
        var match = ResetLink().Match(message.Html);
        match.Success.Should().BeTrue("mailde sıfırlama bağlantısı olmalı");
        message.Html.Should().Contain("http://web.test/sifre-sifirla?token=");
        return Uri.UnescapeDataString(match.Groups[1].Value);
    }

    [Fact]
    public async Task Sifre_sifirlama_maili_gelir_token_tek_kullanimlik_ve_eski_oturumlar_duser()
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken);
        var (_, session) = await _api.CreateReadyUserAsync(admin.AccessToken, companyId, "ayse@firma.com");

        var forgot = await _api.PostAsync(null, "/api/v1/auth/forgot-password", new { email = "Ayse@Firma.com" });
        forgot.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var mail = await factory.Mailpit.WaitForMessageAsync("ayse@firma.com", Ct);
        mail.Subject.Should().Contain("Şifre sıfırlama");
        var token = ExtractToken(mail);

        var reset = await _api.PostAsync(null, "/api/v1/auth/reset-password", new { token, newPassword = "Sifirlandi789" });
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Eski access ve refresh token'lar geçersiz.
        (await _api.GetAsync(session.AccessToken, "/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _api.RefreshRawAsync(session.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Yeni şifreyle giriş; aynı token ikinci kez kullanılamaz.
        (await _api.LoginRawAsync("ayse@firma.com", "Sifirlandi789")).StatusCode.Should().Be(HttpStatusCode.OK);
        var again = await _api.PostAsync(null, "/api/v1/auth/reset-password", new { token, newPassword = "BaskaSifre123" });
        again.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ErrorCodeAsync(again)).Should().Be("INVALID_RESET_TOKEN");
    }

    [Fact]
    public async Task Kayitli_olmayan_epostada_ayni_yanit_doner_ve_mail_gitmez()
    {
        var response = await _api.PostAsync(null, "/api/v1/auth/forgot-password", new { email = "kimse@yok.com" });

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await response.Content.ReadAsStringAsync(Ct)).Should().BeEmpty();
        await Task.Delay(300, Ct);
        (await factory.Mailpit.GetMessagesAsync(Ct)).Should().BeEmpty();
    }

    [Fact]
    public async Task Token_30_dakika_sonra_gecersizdir()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var clockFactory = factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
        {
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(time);
        }));
        var api = new TestApi(clockFactory);

        (await api.PostAsync(null, "/api/v1/auth/forgot-password", new { email = ApiFactory.AdminEmail })).StatusCode.Should().Be(HttpStatusCode.Accepted);
        var token = ExtractToken(await factory.Mailpit.WaitForMessageAsync(ApiFactory.AdminEmail, Ct));

        time.Advance(TimeSpan.FromMinutes(31));

        var reset = await api.PostAsync(null, "/api/v1/auth/reset-password", new { token, newPassword = "Sifirlandi789" });
        reset.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ErrorCodeAsync(reset)).Should().Be("INVALID_RESET_TOKEN");
    }

    [Fact]
    public async Task Yeni_istek_onceki_sifirlama_baglantisini_gecersiz_kilar()
    {
        await _api.PostAsync(null, "/api/v1/auth/forgot-password", new { email = ApiFactory.AdminEmail });
        var firstToken = ExtractToken(await factory.Mailpit.WaitForMessageAsync(ApiFactory.AdminEmail, Ct));
        await factory.Mailpit.DeleteAllAsync();

        await _api.PostAsync(null, "/api/v1/auth/forgot-password", new { email = ApiFactory.AdminEmail });
        var secondToken = ExtractToken(await factory.Mailpit.WaitForMessageAsync(ApiFactory.AdminEmail, Ct));

        (await _api.PostAsync(null, "/api/v1/auth/reset-password", new { token = firstToken, newPassword = "Sifirlandi789" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _api.PostAsync(null, "/api/v1/auth/reset-password", new { token = secondToken, newPassword = "Sifirlandi789" }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
