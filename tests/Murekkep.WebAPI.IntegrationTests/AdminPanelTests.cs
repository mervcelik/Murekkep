using System.Net;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

public sealed class AdminPanelTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Sirket_listesi_arama_filtre_sayfalama_ve_kullanici_sayisi()
    {
        var admin = await _api.LoginAdminAsync();
        var a = await _api.CreateCompanyAsync(admin.AccessToken, "Anadolu Gıda", "1234567890");
        var b = await _api.CreateCompanyAsync(admin.AccessToken, "Boğaziçi Lojistik", "10000000146");
        await _api.CreateCompanyAsync(admin.AccessToken, "Çukurova Tekstil", "1111111114");
        await _api.CreateUserAsync(admin.AccessToken, a, "u1@a.com");
        await _api.CreateUserAsync(admin.AccessToken, a, "u2@a.com");
        await _api.PostAsync(admin.AccessToken, $"/api/v1/admin/companies/{b}/deactivate");

        var all = await TestApi.ReadJsonAsync(await _api.GetAsync(admin.AccessToken, "/api/v1/admin/companies?page=1&pageSize=2"));
        all.GetProperty("totalCount").GetInt32().Should().Be(3);
        all.GetProperty("items").GetArrayLength().Should().Be(2);
        all.GetProperty("hasNext").GetBoolean().Should().BeTrue();
        var first = all.GetProperty("items")[0];
        first.GetProperty("title").GetString().Should().Be("Anadolu Gıda");
        first.GetProperty("userCount").GetInt32().Should().Be(2);

        var search = await TestApi.ReadJsonAsync(await _api.GetAsync(admin.AccessToken, "/api/v1/admin/companies?search=10000000146"));
        search.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).Should().Equal(b);

        var passive = await TestApi.ReadJsonAsync(await _api.GetAsync(admin.AccessToken, "/api/v1/admin/companies?isActive=false"));
        passive.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).Should().Equal(b);

        (await _api.GetAsync(admin.AccessToken, "/api/v1/admin/companies?pageSize=500")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Sirket_detay_duzenleme_ve_kullanici_listesi()
    {
        var admin = await _api.LoginAdminAsync();
        var id = await _api.CreateCompanyAsync(admin.AccessToken);
        await _api.CreateUserAsync(admin.AccessToken, id, "ayse@firma.com");

        var update = await _api.PutAsync(admin.AccessToken, $"/api/v1/admin/companies/{id}",
            new { title = "Yeni Ünvan A.Ş.", taxNumber = "10000000146", taxOffice = "Kadıköy", email = "info@firma.com" });
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        var detail = await TestApi.ReadJsonAsync(await _api.GetAsync(admin.AccessToken, $"/api/v1/admin/companies/{id}"));
        detail.GetProperty("title").GetString().Should().Be("Yeni Ünvan A.Ş.");
        detail.GetProperty("taxOffice").GetString().Should().Be("Kadıköy");
        detail.GetProperty("userCount").GetInt32().Should().Be(1);

        var users = await TestApi.ReadJsonAsync(await _api.GetAsync(admin.AccessToken, $"/api/v1/admin/companies/{id}/users"));
        var user = users.GetProperty("items").EnumerateArray().Single();
        user.GetProperty("email").GetString().Should().Be("ayse@firma.com");
        user.GetProperty("mustChangePassword").GetBoolean().Should().BeTrue();
        user.TryGetProperty("passwordHash", out _).Should().BeFalse();

        (await _api.GetAsync(admin.AccessToken, $"/api/v1/admin/companies/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Gecersiz_vergi_numarasi_ve_zayif_gecici_sifre_400()
    {
        var admin = await _api.LoginAdminAsync();

        var badCompany = await _api.PostAsync(admin.AccessToken, "/api/v1/admin/companies", new { title = "X", taxNumber = "1234567891" });
        badCompany.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ReadJsonAsync(badCompany)).GetProperty("errors").TryGetProperty("taxNumber", out _).Should().BeTrue();

        var id = await _api.CreateCompanyAsync(admin.AccessToken);
        var weak = await _api.PostAsync(admin.AccessToken, $"/api/v1/admin/companies/{id}/users",
            new { fullName = "A", email = "a@a.com", temporaryPassword = "12345" });
        weak.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await TestApi.ReadJsonAsync(weak)).GetProperty("errors").TryGetProperty("temporaryPassword", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Admin_hesabi_kullanici_uclariyla_yonetilemez()
    {
        var admin = await _api.LoginAdminAsync();
        var adminId = admin.User.GetProperty("id").GetGuid();

        (await _api.PostAsync(admin.AccessToken, $"/api/v1/admin/users/{adminId}/deactivate")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
