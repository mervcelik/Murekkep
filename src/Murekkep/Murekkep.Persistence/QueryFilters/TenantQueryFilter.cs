using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Murekkep.Domain.Common;

namespace Murekkep.Persistence.QueryFilters;

public static class TenantQueryFilter
{
    /// <summary>İsimli filtre: sadece Admin/Job kodunda <c>IgnoreQueryFilters([Name])</c> ile kapatılır.</summary>
    public const string Name = "Tenant";

    /// <summary>
    /// <see cref="ITenantEntity"/> uygulayan tüm kök entity'lere <c>e.CompanyId == context.CurrentCompanyId</c>
    /// filtresi ekler. Şirketi olmayan oturumda (SystemAdmin, anonim) hiçbir kiracı kaydı dönmez.
    /// </summary>
    public static ModelBuilder ApplyTenantQueryFilter(this ModelBuilder modelBuilder, Contexts.AppDbContext context)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;
            if (!typeof(ITenantEntity).IsAssignableFrom(clrType) || entityType.BaseType is not null || entityType.IsOwned())
                continue;

            var parameter = Expression.Parameter(clrType, "e");
            var companyId = Expression.Convert(Expression.Property(parameter, nameof(ITenantEntity.CompanyId)), typeof(Guid?));
            // DbContext üzerindeki özelliğe başvuru: EF bunu her sorguda güncel değerle parametreleştirir.
            var current = Expression.Property(Expression.Constant(context), nameof(Contexts.AppDbContext.CurrentCompanyId));
            var lambda = Expression.Lambda(Expression.Equal(companyId, current), parameter);

            modelBuilder.Entity(clrType).HasQueryFilter(Name, lambda);
        }

        return modelBuilder;
    }
}

