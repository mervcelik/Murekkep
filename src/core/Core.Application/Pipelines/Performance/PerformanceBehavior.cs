using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Core.Application.Pipelines.Performance;

/// <summary>Varsayılan eşikten farklı süre isteyen istekler bunu uygular.</summary>
public interface IIntervalRequest
{
    /// <summary>Uyarı eşiği (milisaniye).</summary>
    int Interval { get; }
}

/// <summary>Eşiği aşan istekleri uyarı olarak loglar (varsayılan 500 ms).</summary>
public sealed class PerformanceBehavior<TRequest, TResponse>(ILogger<PerformanceBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public const int DefaultIntervalMs = 500;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var response = await next(cancellationToken);
        var elapsed = Stopwatch.GetElapsedTime(started);

        var threshold = request is IIntervalRequest interval ? interval.Interval : DefaultIntervalMs;
        if (elapsed.TotalMilliseconds > threshold)
        {
            logger.LogWarning("Yavaş istek: {RequestName} {ElapsedMs} ms (eşik {ThresholdMs} ms)",
                typeof(TRequest).Name, (long)elapsed.TotalMilliseconds, threshold);
        }

        return response;
    }
}
