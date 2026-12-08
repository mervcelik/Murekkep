using Core.Application.Pipelines.Caching;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Core.UnitTests.Application;

public sealed class CachingBehaviorTests
{
    public sealed record GetTotals(string CacheKey, bool BypassCache = false) : IRequest<int>, ICachableRequest
    {
        public string? CacheGroupKey => "Totals";
        public TimeSpan? SlidingExpiration => null;
    }

    public sealed record ChangeTotals : IRequest<bool>, ICacheRemoverRequest
    {
        public string? CacheKey => null;
        public bool BypassCache => false;
        public IReadOnlyList<string> CacheGroupKeys => ["Totals"];
    }

    private readonly MemoryDistributedCache _cache = new(Options.Create(new MemoryDistributedCacheOptions()));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ikinci_istek_onbellekten_doner_ve_grup_silinince_yeniden_hesaplanir()
    {
        var calls = 0;
        var caching = new CachingBehavior<GetTotals, int>(_cache, NullLogger<CachingBehavior<GetTotals, int>>.Instance);
        RequestHandlerDelegate<int> handler = _ => Task.FromResult(++calls * 100);

        (await caching.Handle(new GetTotals("t-1"), handler, Ct)).Should().Be(100);
        (await caching.Handle(new GetTotals("t-1"), handler, Ct)).Should().Be(100);
        calls.Should().Be(1);

        var remover = new CacheRemovingBehavior<ChangeTotals, bool>(_cache);
        await remover.Handle(new ChangeTotals(), _ => Task.FromResult(true), Ct);

        (await caching.Handle(new GetTotals("t-1"), handler, Ct)).Should().Be(200);
        (await _cache.GetAsync("Totals", Ct)).Should().NotBeNull("yeni anahtar tekrar gruba eklenir");
    }

    [Fact]
    public async Task BypassCache_onbellegi_kullanmaz()
    {
        var calls = 0;
        var caching = new CachingBehavior<GetTotals, int>(_cache, NullLogger<CachingBehavior<GetTotals, int>>.Instance);
        RequestHandlerDelegate<int> handler = _ => Task.FromResult(++calls);

        await caching.Handle(new GetTotals("t-2", BypassCache: true), handler, Ct);
        await caching.Handle(new GetTotals("t-2", BypassCache: true), handler, Ct);

        calls.Should().Be(2);
        (await _cache.GetAsync("t-2", Ct)).Should().BeNull();
    }
}
