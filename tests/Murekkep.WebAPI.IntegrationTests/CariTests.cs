using System.Net;
using Murekkep.WebAPI.IntegrationTests.Infrastructure;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>Cari kartlar (Faz 2): CRUD, K-055 benzersizlik, kiracı izolasyonu, Türkçe arama.</summary>
public sealed class CariTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly TestApi _api = new(factory);

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<string> CompanyUserTokenAsync(string email = "ayse@firma.com", string companyTaxNumber = "1234567890")
    {
        var admin = await _api.LoginAdminAsync();
        var companyId = await _api.CreateCompanyAsync(admin.AccessToken, $"Şirket {email}", companyTaxNumber);
        var (_, session) = await _api.CreateReadyUserAsync(admin.AccessToken, companyId, email);
        return session.AccessToken;
    }

    private async Task<Guid> CreateCariAsync(string token, string title, string taxNumber)
    {
        var response = await _api.PostAsync(token, "/api/v1/cariler", new { title, taxNumber });
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return (await TestApi.ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task Cari_ekle_getir_duzenle_pasiflestir_aktiflestir_sil()
    {
        var token = await CompanyUserTokenAsync();

        // Ekle: sadece ünvan ve vergi no zorunlu; boş alanlar null kaydedilir
        var create = await _api.PostAsync(token, "/api/v1/cariler", new
        {
            title = "  Deniz Gıda Ltd. Şti. ",
            taxNumber = "1111111114",
            email = "muhasebe@denizgida.com",
            phone = "",
            city = "İzmir",
            contactPerson = "Mehmet Kaya",
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        create.Headers.Location.Should().NotBeNull();
        var created = await TestApi.ReadJsonAsync(create);
        var id = created.GetProperty("id").GetGuid();
        created.GetProperty("title").GetString().Should().Be("Deniz Gıda Ltd. Şti.");
        created.GetProperty("phone").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        created.GetProperty("currency").GetString().Should().Be("TRY");
        created.GetProperty("isActive").GetBoolean().Should().BeTrue();

        // Getir
        var get = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{id}"));
        get.GetProperty("contactPerson").GetString().Should().Be("Mehmet Kaya");

        // Düzenle
        var update = await _api.PutAsync(token, $"/api/v1/cariler/{id}", new
        {
            title = "Deniz Gıda A.Ş.",
            taxNumber = "1111111114",
            taxOffice = "Konak",
            note = "Vade 30 gün",
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await TestApi.ReadJsonAsync(update);
        updated.GetProperty("title").GetString().Should().Be("Deniz Gıda A.Ş.");
        updated.GetProperty("email").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        updated.GetProperty("note").GetString().Should().Be("Vade 30 gün");

        // Pasifleştir → listede pasif filtresiyle görünür
        (await _api.PostAsync(token, $"/api/v1/cariler/{id}/deactivate")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var passive = await TestApi.ReadJsonAsync(await _api.GetAsync(token, "/api/v1/cariler?isActive=false"));
        passive.GetProperty("totalCount").GetInt32().Should().Be(1);
        var active = await TestApi.ReadJsonAsync(await _api.GetAsync(token, "/api/v1/cariler?isActive=true"));
        active.GetProperty("totalCount").GetInt32().Should().Be(0);

        // Aktifleştir
        (await _api.PostAsync(token, $"/api/v1/cariler/{id}/activate")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler/{id}"))).GetProperty("isActive").GetBoolean().Should().BeTrue();

        // Sil (hareketi yok) → artık bulunamaz; aynı vergi no ile yeniden eklenebilir
        (await _api.DeleteAsync(token, $"/api/v1/cariler/{id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _api.GetAsync(token, $"/api/v1/cariler/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        await CreateCariAsync(token, "Deniz Gıda Yeni", "1111111114");
    }

    [Fact]
    public async Task Ayni_vergi_no_ile_ikinci_cari_409_doner_pasif_cari_de_sayilir()
    {
        var token = await CompanyUserTokenAsync();
        var first = await CreateCariAsync(token, "Birinci Ltd.", "2222222224");

        var duplicate = await _api.PostAsync(token, "/api/v1/cariler", new { title = "İkinci Ltd.", taxNumber = "2222222224" });
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TestApi.ErrorCodeAsync(duplicate)).Should().Be("CARI_TAX_NUMBER_EXISTS");

        // Pasif cari de numarayı tutar (K-055)
        await _api.PostAsync(token, $"/api/v1/cariler/{first}/deactivate");
        (await _api.PostAsync(token, "/api/v1/cariler", new { title = "Üçüncü", taxNumber = "2222222224" }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Düzenlemede başka carinin numarasına geçilemez; kendi numarasıyla kaydetmek serbesttir
        var second = await CreateCariAsync(token, "Dördüncü", "3333333339");
        (await _api.PutAsync(token, $"/api/v1/cariler/{second}", new { title = "Dördüncü", taxNumber = "2222222224" }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await _api.PutAsync(token, $"/api/v1/cariler/{second}", new { title = "Dördüncü Ltd.", taxNumber = "3333333339" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Farkli_sirketler_ayni_vergi_no_ile_cari_acabilir()
    {
        var tokenA = await CompanyUserTokenAsync("a@a.com", "1234567890");
        var tokenB = await CompanyUserTokenAsync("b@b.com", "10000000146");

        await CreateCariAsync(tokenA, "Ortak Tedarikçi", "4444444444");
        await CreateCariAsync(tokenB, "Ortak Tedarikçi", "4444444444");
    }

    [Fact]
    public async Task A_sirketi_B_sirketinin_carisini_goremez_duzenleyemez_silemez()
    {
        var tokenA = await CompanyUserTokenAsync("a@a.com", "1234567890");
        var tokenB = await CompanyUserTokenAsync("b@b.com", "10000000146");
        var cariB = await CreateCariAsync(tokenB, "B'nin Carisi", "5555555553");

        (await _api.GetAsync(tokenA, $"/api/v1/cariler/{cariB}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.PutAsync(tokenA, $"/api/v1/cariler/{cariB}", new { title = "Ele geçirildi", taxNumber = "5555555553" }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.PostAsync(tokenA, $"/api/v1/cariler/{cariB}/deactivate")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await _api.DeleteAsync(tokenA, $"/api/v1/cariler/{cariB}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var listA = await TestApi.ReadJsonAsync(await _api.GetAsync(tokenA, "/api/v1/cariler"));
        listA.GetProperty("totalCount").GetInt32().Should().Be(0);

        // Gövdeye companyId konsa bile kayıt kullanıcının şirketine yazılır
        var injected = await _api.PostAsync(tokenA, "/api/v1/cariler",
            new { title = "A'nın Carisi", taxNumber = "1111111114", companyId = Guid.NewGuid() });
        injected.StatusCode.Should().Be(HttpStatusCode.Created);
        var listB = await TestApi.ReadJsonAsync(await _api.GetAsync(tokenB, "/api/v1/cariler"));
        listB.GetProperty("totalCount").GetInt32().Should().Be(1);

        var after = await TestApi.ReadJsonAsync(await _api.GetAsync(tokenB, $"/api/v1/cariler/{cariB}"));
        after.GetProperty("title").GetString().Should().Be("B'nin Carisi");
        after.GetProperty("isActive").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task SystemAdmin_cari_uclarina_403_alir()
    {
        var admin = await _api.LoginAdminAsync();
        (await _api.GetAsync(admin.AccessToken, "/api/v1/cariler")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _api.PostAsync(admin.AccessToken, "/api/v1/cariler", new { title = "X", taxNumber = "1234567890" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("ışık")]
    [InlineData("IŞIK")]
    [InlineData("Işık")]
    [InlineData("inşaat")]
    [InlineData("İNŞAAT")]
    public async Task Turkce_karakterli_unvan_buyuk_kucuk_harf_duyarsiz_bulunur(string search)
    {
        var token = await CompanyUserTokenAsync();
        await CreateCariAsync(token, "IŞIK İnşaat Ltd.", "1111111114");
        await CreateCariAsync(token, "Deniz Gıda", "2222222224");

        var result = await TestApi.ReadJsonAsync(await _api.GetAsync(token, $"/api/v1/cariler?search={Uri.EscapeDataString(search)}"));

        result.GetProperty("totalCount").GetInt32().Should().Be(1);
        result.GetProperty("items")[0].GetProperty("title").GetString().Should().Be("IŞIK İnşaat Ltd.");
    }

    [Fact]
    public async Task Liste_vergi_no_ile_aranir_unvana_gore_sirali_ve_sayfalidir()
    {
        var token = await CompanyUserTokenAsync();
        await CreateCariAsync(token, "Çınar Ltd.", "3333333339");
        await CreateCariAsync(token, "Akın A.Ş.", "1111111114");
        await CreateCariAsync(token, "Zeytin Koop.", "2222222224");

        var byTax = await TestApi.ReadJsonAsync(await _api.GetAsync(token, "/api/v1/cariler?search=33333"));
        byTax.GetProperty("items")[0].GetProperty("title").GetString().Should().Be("Çınar Ltd.");

        var page1 = await TestApi.ReadJsonAsync(await _api.GetAsync(token, "/api/v1/cariler?page=1&pageSize=2"));
        page1.GetProperty("totalCount").GetInt32().Should().Be(3);
        page1.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("title").GetString())
            .Should().Equal("Akın A.Ş.", "Çınar Ltd."); // Türkçe sıralama: Ç, C'den sonra Z'den önce
        var page2 = await TestApi.ReadJsonAsync(await _api.GetAsync(token, "/api/v1/cariler?page=2&pageSize=2"));
        page2.GetProperty("items")[0].GetProperty("title").GetString().Should().Be("Zeytin Koop.");
        page2.GetProperty("hasNext").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Gecersiz_cari_alan_bazli_400_doner()
    {
        var token = await CompanyUserTokenAsync();

        var response = await _api.PostAsync(token, "/api/v1/cariler", new { title = "", taxNumber = "1234567891", email = "x@" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errors = (await TestApi.ReadJsonAsync(response)).GetProperty("errors");
        errors.TryGetProperty("title", out _).Should().BeTrue();
        errors.TryGetProperty("taxNumber", out _).Should().BeTrue();
        errors.TryGetProperty("email", out _).Should().BeTrue();
    }
}
