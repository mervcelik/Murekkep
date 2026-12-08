using System.Diagnostics;
using Core.CrossCuttingConcerns.Logging;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Core.Application.Pipelines.Logging;

/// <summary>Her isteğin adını, süresini ve sonucunu yapılandırılmış olarak loglar. İstek gövdesi loglanmaz (kişisel veri).</summary>
public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var succeeded = false;
        try
        {
            var response = await next(cancellationToken);
            succeeded = true;
            return response;
        }
        finally
        {
            var detail = new LogDetail(typeof(TRequest).Name, Stopwatch.GetElapsedTime(started), succeeded);
            logger.LogInformation("{RequestName} {Outcome} ({ElapsedMs} ms)",
                detail.RequestName, detail.Succeeded ? "tamamlandı" : "hata verdi", (long)detail.Elapsed.TotalMilliseconds);
        }
    }
}
