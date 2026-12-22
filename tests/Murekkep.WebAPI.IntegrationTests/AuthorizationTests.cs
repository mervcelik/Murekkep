using System.Net;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>Rol ayrımı ve kiracı izolasyonu.</summary>
public sealed class AuthorizationTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Sirket_kullanicisi_admin_uclarina_403_alir()
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken);
        var (userId, user) = await _api.CreateReadyUserAsync(admin.AccessToken, companyId, "ayse@firma.com");

        var requests = new[]
        {
            _api.GetAsync(user.AccessToken, "/api/v1/admin/companies"),
            _api.GetAsync(user.AccessToken, $"/api/v1/admin/companies/{companyId}"),
            _api.PostAsync(user.AccessToken, "/api/v1/admin/companies", new { title = "X", taxNumber = "1234567890" }),
            _api.PostAsync(user.AccessToken, $"/api/v1/admin/users/{userId}/deactivate"),
            _api.PostAsync(user.AccessToken, $"/api/v1/admin/companies/{companyId}/users",
                new { fullName = "Y", email = "y@firma.com", temporaryPassword = TestApi.DefaultPassword }),
        };

        foreach (var response in await Task.WhenAll(requests))
        {
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await TestApi.ErrorCodeAsync(response)).Should().Be("FORBIDDEN");
        }
    }

    [Fact]
    public async Task SystemAdmin_sirket_uclarina_403_alir()
    {
        var admin = await _api.LoginAdminAsync();

        (await _api.GetAsync(admin.AccessToken, "/api/v1/company")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _api.PutAsync(admin.AccessToken, "/api/v1/company", new { title = "X", taxNumber = "1234567890" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_sirketinin_kullanicisi_B_sirketinin_bilgilerini_goremez_ve_duzenleyemez()
    {
        var admin = await _api.LoginAdminAsync();
        var companyA = await _api.CreateCompanyAsync(admin.AccessToken, "A Ticaret", "1234567890");
        var companyB = await _api.CreateCompanyAsync(admin.AccessToken, "B Sanayi", "10000000146");
        var (_, userA) = await _api.CreateReadyUserAsync(admin.AccessToken, companyA, "a@a.com");
        var (_, userB) = await _api.CreateReadyUserAsync(admin.AccessToken, companyB, "b@b.com");

        var seenByA = await TestApi.ReadJsonAsync(await _api.GetAsync(userA.AccessToken, "/api/v1/company"));
        seenByA.GetProperty("id").GetGuid().Should().Be(companyA);

        // Gövdeye B'nin kimliği konsa bile şirket token'dan gelir: A güncellenir, B değişmez.
        var update = await _api.PutAsync(userA.AccessToken, "/api/v1/company",
            new { id = companyB, companyId = companyB, title = "A Ticaret Ltd.", taxNumber = "1234567890", city = "Ankara" });
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        (await TestApi.ReadJsonAsync(update)).GetProperty("id").GetGuid().Should().Be(companyA);

        var seenByB = await TestApi.ReadJsonAsync(await _api.GetAsync(userB.AccessToken, "/api/v1/company"));
        seenByB.GetProperty("id").GetGuid().Should().Be(companyB);
        seenByB.GetProperty("title").GetString().Should().Be("B Sanayi");

        // Kullanıcı kendi şirketini pasifleştiremez/aktifliğini değiştiremez (alan yok sayılır).
        var withIsActive = await _api.PutAsync(userA.AccessToken, "/api/v1/company",
            new { title = "A Ticaret Ltd.", taxNumber = "1234567890", isActive = false });
        (await TestApi.ReadJsonAsync(withIsActive)).GetProperty("isActive").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Sirket_bilgisi_dogrulamasi_alan_bazli_hata_doner()
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken);
        var (_, user) = await _api.CreateReadyUserAsync(admin.AccessToken, companyId, "ayse@firma.com");

        var response = await _api.PutAsync(user.AccessToken, "/api/v1/company", new { title = "", taxNumber = "1234567891", email = "x" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await TestApi.ReadJsonAsync(response)).GetProperty("errors");
        errors.TryGetProperty("title", out _).Should().BeTrue();
        errors.TryGetProperty("taxNumber", out _).Should().BeTrue();
        errors.TryGetProperty("email", out _).Should().BeTrue();
    }
}
