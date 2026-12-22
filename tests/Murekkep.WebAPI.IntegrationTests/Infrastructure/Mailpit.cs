using System.Net.Http.Json;
using System.Text.Json;

namespace Murekkep.WebAPI.IntegrationTests.Infrastructure;

/// <summary>Mailpit HTTP API'si: yakalanan mailleri okur ve siler.</summary>
public sealed class Mailpit(Uri baseAddress)
{
    private readonly HttpClient _http = new() { BaseAddress = baseAddress };

    public sealed record Message(string Id, string To, string Subject, string Html);

    public sealed record Part(string PartId, string FileName, string ContentType);

    public sealed record Detail(
        string Id,
        IReadOnlyList<string> To,
        IReadOnlyList<string> Bcc,
        string FromAddress,
        string Subject,
        string Html,
        IReadOnlyList<Part> Attachments,
        IReadOnlyList<Part> Inline);

    public async Task<Detail> GetDetailAsync(string id, CancellationToken cancellationToken = default)
    {
        var d = await _http.GetFromJsonAsync<JsonElement>($"/api/v1/message/{id}", cancellationToken);
        static IReadOnlyList<string> Addresses(JsonElement e) =>
            e.ValueKind == JsonValueKind.Array ? e.EnumerateArray().Select(a => a.GetProperty("Address").GetString()!).ToList() : [];
        static IReadOnlyList<Part> Parts(JsonElement e) =>
            e.ValueKind == JsonValueKind.Array
                ? e.EnumerateArray().Select(a => new Part(a.GetProperty("PartID").GetString()!, a.GetProperty("FileName").GetString() ?? "",
                    a.GetProperty("ContentType").GetString() ?? "")).ToList()
                : [];
        return new Detail(id, Addresses(d.GetProperty("To")), Addresses(d.GetProperty("Bcc")),
            d.GetProperty("From").GetProperty("Address").GetString()!, d.GetProperty("Subject").GetString()!,
            d.GetProperty("HTML").GetString() ?? string.Empty, Parts(d.GetProperty("Attachments")), Parts(d.GetProperty("Inline")));
    }

    public Task<byte[]> DownloadPartAsync(string messageId, string partId, CancellationToken cancellationToken = default) =>
        _http.GetByteArrayAsync(new Uri($"/api/v1/message/{messageId}/part/{partId}", UriKind.Relative), cancellationToken);

    public async Task DeleteAllAsync() =>
        (await _http.DeleteAsync(new Uri("/api/v1/messages", UriKind.Relative))).EnsureSuccessStatusCode();

    public async Task<IReadOnlyList<Message>> GetMessagesAsync(CancellationToken cancellationToken = default)
    {
        var list = await _http.GetFromJsonAsync<JsonElement>("/api/v1/messages", cancellationToken);
        var result = new List<Message>();
        foreach (var item in list.GetProperty("messages").EnumerateArray())
        {
            var id = item.GetProperty("ID").GetString()!;
            var detail = await _http.GetFromJsonAsync<JsonElement>($"/api/v1/message/{id}", cancellationToken);
            result.Add(new Message(
                id,
                item.GetProperty("To")[0].GetProperty("Address").GetString()!,
                item.GetProperty("Subject").GetString()!,
                detail.GetProperty("HTML").GetString() ?? string.Empty));
        }

        return result;
    }

    /// <summary>Belirtilen adrese mail gelene kadar bekler (gönderim eşzamanlı olsa da Mailpit kaydı kısa gecikebilir).</summary>
    public async Task<Message> WaitForMessageAsync(string to, CancellationToken cancellationToken = default)
    {
        for (var i = 0; i < 50; i++)
        {
            var message = (await GetMessagesAsync(cancellationToken))
                .FirstOrDefault(m => string.Equals(m.To, to, StringComparison.OrdinalIgnoreCase));
            if (message is not null) return message;
            await Task.Delay(100, cancellationToken);
        }

        throw new TimeoutException($"{to} adresine mail gelmedi.");
    }
}
