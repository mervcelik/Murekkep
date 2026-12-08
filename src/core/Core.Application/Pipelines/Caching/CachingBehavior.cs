using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace Core.Application.Pipelines.Caching;

/// <summary>
/// Sonucu önbelleğe alınabilecek sorgular. Anahtarlar kiracıya özgü olmalıdır
/// (çok kiracılı projede şirket kimliği anahtara eklenir — bu, uygulayan projenin sorumluluğudur).
/// </summary>
public interface ICachableRequest
{
    string CacheKey { get; }
    bool BypassCache { get; }
    /// <summary>Toplu silme için anahtarın ekleneceği grup (ör. <c>Cariler-{companyId}</c>).</summary>
    string? CacheGroupKey { get; }
    TimeSpan? SlidingExpiration { get; }
}

public sealed class CachingBehavior<TRequest, TResponse>(
    IDistributedCache cache, ILogger<CachingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ICachableRequest
{
    public static readonly TimeSpan DefaultSlidingExpiration = TimeSpan.FromMinutes(30);

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request.BypassCache)
            return await next(cancellationToken);

        var cached = await cache.GetAsync(request.CacheKey, cancellationToken);
        if (cached is not null)
        {
            var value = JsonSerializer.Deserialize<TResponse>(cached);
            if (value is not null)
            {
                logger.LogDebug("Önbellekten: {CacheKey}", request.CacheKey);
                return value;
            }
        }

        var response = await next(cancellationToken);

        var options = new DistributedCacheEntryOptions
        {
            SlidingExpiration = request.SlidingExpiration ?? DefaultSlidingExpiration,
        };
        await cache.SetAsync(request.CacheKey, JsonSerializer.SerializeToUtf8Bytes(response), options, cancellationToken);

        if (request.CacheGroupKey is not null)
            await CacheGroups.AddKeyAsync(cache, request.CacheGroupKey, request.CacheKey, options, cancellationToken);

        return response;
    }
}
