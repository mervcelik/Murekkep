using Microsoft.EntityFrameworkCore;
using Core.Persistence.Dynamic;
using Microsoft.Extensions.Time.Testing;

namespace Core.UnitTests.Persistence;

public sealed class EfRepositoryBaseTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _db.Dispose();

    private ProductRepository NewRepository() => new(_db.CreateContext(), _time);

    private async Task SeedAsync(int count)
    {
        var repository = NewRepository();
        var products = Enumerable.Range(1, count)
            .Select(i => new Product { Name = $"Ürün {i:D2}", Quantity = i })
            .ToList();
        await repository.AddRangeAsync(products, Ct);
    }

    [Fact]
    public async Task AddAsync_kaydeder_ve_GetAsync_ile_okunur()
    {
        var product = new Product { Name = "Çimento", Quantity = 5 };

        await NewRepository().AddAsync(product, Ct);
        var loaded = await NewRepository().GetAsync(p => p.Id == product.Id, cancellationToken: Ct);

        loaded.Should().NotBeNull();
        loaded!.Name.Should().Be("Çimento");
        loaded.Quantity.Should().Be(5);
    }

    [Fact]
    public async Task UpdateAsync_degisikligi_kaydeder()
    {
        var product = new Product { Name = "Kum", Quantity = 1 };
        await NewRepository().AddAsync(product, Ct);

        var repository = NewRepository();
        var tracked = await repository.GetAsync(p => p.Id == product.Id, cancellationToken: Ct);
        tracked!.Quantity = 42;
        await repository.UpdateAsync(tracked, Ct);

        var reloaded = await NewRepository().GetAsync(p => p.Id == product.Id, cancellationToken: Ct);
        reloaded!.Quantity.Should().Be(42);
    }

    [Fact]
    public async Task DeleteAsync_varsayilan_olarak_yumusak_siler()
    {
        var product = new Product { Name = "Tuğla" };
        await NewRepository().AddAsync(product, Ct);

        await NewRepository().DeleteAsync(product, cancellationToken: Ct);

        var repository = NewRepository();
        (await repository.GetAsync(p => p.Id == product.Id, cancellationToken: Ct)).Should().BeNull();
        (await repository.AnyAsync(p => p.Id == product.Id, cancellationToken: Ct)).Should().BeFalse();

        var deleted = await repository.GetAsync(p => p.Id == product.Id, withDeleted: true, cancellationToken: Ct);
        deleted.Should().NotBeNull();
        deleted!.DeletedAt.Should().Be(_time.GetUtcNow().UtcDateTime);
        deleted.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_permanent_kaydi_veritabanindan_kaldirir()
    {
        var product = new Product { Name = "Demir" };
        await NewRepository().AddAsync(product, Ct);

        await NewRepository().DeleteAsync(product, permanent: true, cancellationToken: Ct);

        (await NewRepository().AnyAsync(p => p.Id == product.Id, withDeleted: true, cancellationToken: Ct))
            .Should().BeFalse();
    }

    [Fact]
    public async Task GetListAsync_sayfalar_ve_toplam_sayiyi_dondurur()
    {
        await SeedAsync(25);

        var page = await NewRepository().GetListAsync(
            orderBy: q => q.OrderBy(p => p.Quantity), page: 2, pageSize: 10, cancellationToken: Ct);

        page.Items.Should().HaveCount(10);
        page.Items.Select(p => p.Quantity).Should().Equal(Enumerable.Range(11, 10));
        page.Page.Should().Be(2);
        page.PageSize.Should().Be(10);
        page.TotalCount.Should().Be(25);
        page.TotalPages.Should().Be(3);
        page.HasPrevious.Should().BeTrue();
        page.HasNext.Should().BeTrue();
    }

    [Fact]
    public async Task GetListAsync_son_sayfada_HasNext_false_olur_ve_silinenleri_saymaz()
    {
        await SeedAsync(25);
        var repository = NewRepository();
        var first = await repository.GetAsync(p => p.Quantity == 1, cancellationToken: Ct);
        await repository.DeleteAsync(first!, cancellationToken: Ct);

        var page = await NewRepository().GetListAsync(
            orderBy: q => q.OrderBy(p => p.Quantity), page: 3, pageSize: 10, cancellationToken: Ct);

        page.TotalCount.Should().Be(24);
        page.Items.Should().HaveCount(4);
        page.HasNext.Should().BeFalse();
    }

    [Fact]
    public async Task GetListAsync_bos_tabloda_bos_sayfa_doner()
    {
        var page = await NewRepository().GetListAsync(cancellationToken: Ct);

        page.Items.Should().BeEmpty();
        page.TotalCount.Should().Be(0);
        page.TotalPages.Should().Be(0);
        page.HasNext.Should().BeFalse();
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    public async Task GetListAsync_gecersiz_sayfalamayi_reddeder(int page, int pageSize)
    {
        var act = () => NewRepository().GetListAsync(page: page, pageSize: pageSize, cancellationToken: Ct);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task GetListAsync_varsayilan_olarak_takip_etmez()
    {
        await SeedAsync(1);
        await using var context = _db.CreateContext();
        var repository = new ProductRepository(context, _time);

        await repository.GetListAsync(cancellationToken: Ct);

        context.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task GetListByDynamicAsync_filtre_ve_siralamayi_uygular()
    {
        await SeedAsync(20);
        var dynamic = new DynamicQuery
        {
            Filter = new Filter { Field = "Quantity", Operator = FilterOperator.Gt, Value = "15" },
            Sort = [new Sort("Quantity", SortDirection.Desc)],
        };

        var page = await NewRepository().GetListByDynamicAsync(dynamic, pageSize: 3, cancellationToken: Ct);

        page.TotalCount.Should().Be(5);
        page.Items.Select(p => p.Quantity).Should().Equal(20, 19, 18);
    }

    [Fact]
    public async Task GetAsync_include_ile_iliskili_kaydi_getirir()
    {
        await using (var context = _db.CreateContext())
        {
            var category = new Category { Id = Guid.CreateVersion7(), Name = "Yapı" };
            context.Categories.Add(category);
            context.Products.Add(new Product { Name = "Alçı", CategoryId = category.Id });
            await context.SaveChangesAsync(Ct);
        }

        var loaded = await NewRepository().GetAsync(
            p => p.Name == "Alçı", include: q => q.Include(p => p.Category!), cancellationToken: Ct);

        loaded!.Category!.Name.Should().Be("Yapı");
    }
}
