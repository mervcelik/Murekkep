using Core.Domain.Entities;
using Core.Persistence.QueryFilters;
using Core.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Core.UnitTests.Persistence;

public enum ProductKind
{
    Goods,
    Service,
}

public sealed class Category : Entity<Guid>
{
    public string Name { get; set; } = string.Empty;
}

public sealed class Product : Entity<Guid>
{
    public Product() => Id = Guid.CreateVersion7();

    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public ProductKind Kind { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public string? Note { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
}

public sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().HasOne(p => p.Category).WithMany().HasForeignKey(p => p.CategoryId);
        modelBuilder.ApplySoftDeleteQueryFilter();
    }
}

public sealed class ProductRepository(TestDbContext context, TimeProvider? timeProvider = null)
    : EfRepositoryBase<Product, Guid, TestDbContext>(context, timeProvider);

/// <summary>Her test için ayrı, bellekte SQLite veritabanı (bağlantı açık kaldıkça yaşar).</summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteTestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public TestDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TestDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}
