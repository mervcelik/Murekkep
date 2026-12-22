using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Murekkep.WebAPI.IntegrationTests.Infrastructure;

public sealed record Session(string AccessToken, string? RefreshToken, JsonElement User);

/// <summary>Entegrasyon testlerinde sık kullanılan API çağrıları.</summary>
public sealed class TestApi(WebApplicationFactory<Program> factory)
{
    public const string DefaultPassword = "Gecici123";
    public const string NewPassword = "YeniSifre456";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Mobil istemci gibi davranan istemci: refresh token gövdede taşınır (cookie gerekmez).</summary>
    public HttpClient Client(string? accessToken = null, bool mobile = true)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        if (mobile) client.DefaultRequestHeaders.Add("X-Client-Type", "mobile");
        if (accessToken is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    public async Task<HttpResponseMessage> LoginRawAsync(string email, string password, bool mobile = true)
    {
        using var client = Client(mobile: mobile);
        return await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password }, Ct);
    }

    public async Task<Session> LoginAsync(string email, string password)
    {
        var response = await LoginRawAsync(email, password);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return await ReadSessionAsync(response);
    }

    public Task<Session> LoginAdminAsync() => LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

    public async Task<HttpResponseMessage> RefreshRawAsync(string? refreshToken)
    {
        using var client = Client();
        return await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken }, Ct);
    }

    public async Task<Session> RefreshAsync(string refreshToken)
    {
        var response = await RefreshRawAsync(refreshToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return await ReadSessionAsync(response);
    }

    public async Task<HttpResponseMessage> GetAsync(string? accessToken, string url)
    {
        using var client = Client(accessToken);
        return await client.GetAsync(new Uri(url, UriKind.Relative), Ct);
    }

    public async Task<HttpResponseMessage> PostAsync(string? accessToken, string url, object? body = null)
    {
        using var client = Client(accessToken);
        return await client.PostAsJsonAsync(url, body ?? new { }, Ct);
    }

    public async Task<HttpResponseMessage> PutAsync(string? accessToken, string url, object body)
    {
        using var client = Client(accessToken);
        return await client.PutAsJsonAsync(url, body, Ct);
    }

    public async Task<HttpResponseMessage> DeleteAsync(string? accessToken, string url)
    {
        using var client = Client(accessToken);
        return await client.DeleteAsync(new Uri(url, UriKind.Relative), Ct);
    }

    /// <summary>Multipart dosya yükleme (alan adı <c>file</c>).</summary>
    public async Task<HttpResponseMessage> PutFileAsync(string? accessToken, string url, byte[] content, string fileName,
        string contentType = "application/pdf")
    {
        using var client = Client(accessToken);
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return await client.PutAsync(url, form, Ct);
    }

    /// <summary>Multipart dosya gönderimi, POST (alan adı <c>file</c>).</summary>
    public async Task<HttpResponseMessage> PostFileAsync(string? accessToken, string url, byte[] content, string fileName,
        string contentType = "application/octet-stream")
    {
        using var client = Client(accessToken);
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return await client.PostAsync(url, form, Ct);
    }

    public async Task<Guid> CreateCompanyAsync(string adminToken, string title = "Örnek Ticaret A.Ş.", string taxNumber = "1234567890")
    {
        var response = await PostAsync(adminToken, "/api/v1/admin/companies", new { title, taxNumber, city = "İstanbul" });
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return (await ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    public async Task<Guid> CreateUserAsync(string adminToken, Guid companyId, string email, string password = DefaultPassword)
    {
        var response = await PostAsync(adminToken, $"/api/v1/admin/companies/{companyId}/users",
            new { fullName = "Test Kullanıcı", email, temporaryPassword = password });
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync(Ct));
        return (await ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    /// <summary>Kullanıcıyı oluşturur, giriş yaptırır ve geçici şifresini değiştirir; kullanıma hazır oturum döner.</summary>
    public async Task<(Guid UserId, Session Session)> CreateReadyUserAsync(string adminToken, Guid companyId, string email)
    {
        var userId = await CreateUserAsync(adminToken, companyId, email);
        var first = await LoginAsync(email, DefaultPassword);
        var response = await PostAsync(first.AccessToken, "/api/v1/auth/change-password",
            new { currentPassword = DefaultPassword, newPassword = NewPassword });
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (userId, await ReadSessionAsync(response));
    }

    public static async Task<Session> ReadSessionAsync(HttpResponseMessage response)
    {
        var json = await ReadJsonAsync(response);
        return new Session(
            json.GetProperty("accessToken").GetString()!,
            json.GetProperty("refreshToken").ValueKind == JsonValueKind.String ? json.GetProperty("refreshToken").GetString() : null,
            json.GetProperty("user"));
    }

    public static Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<JsonElement>(Ct);

    public static async Task<string?> ErrorCodeAsync(HttpResponseMessage response)
    {
        var json = await ReadJsonAsync(response);
        return json.TryGetProperty("errorCode", out var code) ? code.GetString() : null;
    }
}
