using Core.Application.Pipelines.Caching;
using Core.Application.Pipelines.Logging;
using Core.Application.Pipelines.Performance;
using Core.Application.Pipelines.Transaction;
using Core.Application.Pipelines.Validation;
using Microsoft.Extensions.DependencyInjection;

namespace Core.Application.Pipelines;

public static class PipelineRegistration
{
    /// <summary>
    /// Pipeline'ları belgelenen sırayla ekler (dıştan içe):
    /// Logging → Performance → Validation → Caching → CacheRemoving → Transaction → Handler.
    /// Kısıtlı (ör. <see cref="ITransactionalRequest"/>) davranışlar sadece işaretli isteklerde çalışır.
    /// </summary>
    public static MediatRServiceConfiguration AddCorePipelines(this MediatRServiceConfiguration cfg)
    {
        cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
        cfg.AddOpenBehavior(typeof(PerformanceBehavior<,>));
        cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        cfg.AddOpenBehavior(typeof(CachingBehavior<,>));
        cfg.AddOpenBehavior(typeof(CacheRemovingBehavior<,>));
        cfg.AddOpenBehavior(typeof(TransactionScopeBehavior<,>));
        return cfg;
    }
}
