using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;

namespace Core.Application.Pipelines.Caching;

/// <summary>Başarılı olunca ilgili önbellek kayıtlarını silen komutlar.</summary>
public interface ICacheRemoverRequest
{
    string? CacheKey { get; }
    bool BypassCache { get; }
    IReadOnlyList<string> CacheGroupKeys { get; }
}

public sealed class CacheRemovingBehavior<TRequest, TResponse>(IDistributedCache cache)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ICacheRemoverRequest
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var response = await next(cancellationToken);
        if (request.BypassCache)
            return response;

        if (request.CacheKey is not null)
            await cache.RemoveAsync(request.CacheKey, cancellationToken);

        foreach (var groupKey in request.CacheGroupKeys)
            await CacheGroups.RemoveGroupAsync(cache, groupKey, cancellationToken);

        return response;
    }
}

internal static class CacheGroups
{
    public static async Task AddKeyAsync(
        IDistributedCache cache, string groupKey, string key,
        DistributedCacheEntryOptions options, CancellationToken cancellationToken)
    {
        var keys = await GetKeysAsync(cache, groupKey, cancellationToken);
        if (keys.Add(key))
            await cache.SetAsync(groupKey, JsonSerializer.SerializeToUtf8Bytes(keys), options, cancellationToken);
    }

    public static async Task RemoveGroupAsync(IDistributedCache cache, string groupKey, CancellationToken cancellationToken)
    {
        var keys = await GetKeysAsync(cache, groupKey, cancellationToken);
        foreach (var key in keys)
            await cache.RemoveAsync(key, cancellationToken);
        await cache.RemoveAsync(groupKey, cancellationToken);
    }

    private static async Task<HashSet<string>> GetKeysAsync(
        IDistributedCache cache, string groupKey, CancellationToken cancellationToken)
    {
        var bytes = await cache.GetAsync(groupKey, cancellationToken);
        return bytes is null
            ? new HashSet<string>(StringComparer.Ordinal)
            : JsonSerializer.Deserialize<HashSet<string>>(bytes) ?? new HashSet<string>(StringComparer.Ordinal);
    }
}
