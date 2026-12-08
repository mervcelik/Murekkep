using Core.Application.Pipelines.Caching;
using Core.Application.Pipelines.Logging;
using Core.Application.Pipelines.Performance;
using Core.Application.Pipelines.Transaction;
using Core.Application.Pipelines.Validation;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Murekkep.Application.UnitTests;

public sealed class ApplicationServiceRegistrationTests
{
    /// <summary>Tüm işaret arayüzlerini taşıyan istek: bütün pipeline'lar devreye girer.</summary>
    public sealed record FullyMarkedRequest : IRequest<int>, ICachableRequest, ICacheRemoverRequest, ITransactionalRequest
    {
        public string CacheKey => "k";
        public bool BypassCache => true;
        public string? CacheGroupKey => null;
        public TimeSpan? SlidingExpiration => null;
        string? ICacheRemoverRequest.CacheKey => null;
        public IReadOnlyList<string> CacheGroupKeys => [];
    }

    public sealed record PlainRequest : IRequest<int>;

    private static ServiceProvider BuildProvider() =>
        new ServiceCollection()
            .AddLogging()
            .AddApplicationServices(new ConfigurationBuilder().Build())
            .BuildServiceProvider();

    [Fact]
    public void Pipelinelar_belgelenen_sirada_kayitlidir()
    {
        using var provider = BuildProvider();

        var behaviors = provider.GetServices<IPipelineBehavior<FullyMarkedRequest, int>>()
            .Select(b => b.GetType().GetGenericTypeDefinition())
            .ToList();

        // 02-MIMARI.md §2.4: Logging → Performance → Validation → Caching/CacheRemoving → Transaction → Handler
        behaviors.Should().Equal(
            typeof(LoggingBehavior<,>),
            typeof(PerformanceBehavior<,>),
            typeof(ValidationBehavior<,>),
            typeof(CachingBehavior<,>),
            typeof(CacheRemovingBehavior<,>),
            typeof(TransactionScopeBehavior<,>));
    }

    [Fact]
    public void Isaretsiz_istekte_kisitli_pipelinelar_calismaz()
    {
        using var provider = BuildProvider();

        var behaviors = provider.GetServices<IPipelineBehavior<PlainRequest, int>>()
            .Select(b => b.GetType().GetGenericTypeDefinition())
            .ToList();

        behaviors.Should().Equal(typeof(LoggingBehavior<,>), typeof(PerformanceBehavior<,>), typeof(ValidationBehavior<,>));
    }
}
