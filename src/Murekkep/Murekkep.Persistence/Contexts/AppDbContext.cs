using Core.Persistence.QueryFilters;
using Microsoft.EntityFrameworkCore;

namespace Murekkep.Persistence.Contexts;

/// <summary>
/// Uygulamanın tek veritabanı bağlamı. Global filtreler:
/// yumuşak silme (<see cref="QueryFilterNames.SoftDelete"/>) — kiracı filtresi Faz 1'de eklenecek.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.ApplySoftDeleteQueryFilter();
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Para alanları decimal(18,2); miktar/fiyat gibi istisnalar entity yapılandırmasında belirtilir.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<string>().HaveMaxLength(500);
    }
}
