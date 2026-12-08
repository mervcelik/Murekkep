using System.Linq.Expressions;
using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Core.Persistence.QueryFilters;

/// <summary>
/// İsimli global sorgu filtreleri (EF Core 10). İsimli olduğu için sadece yumuşak silme filtresi
/// kapatılabilir; diğer filtreler (ör. kiracı filtresi) etkin kalır.
/// </summary>
public static class QueryFilterNames
{
    public const string SoftDelete = "SoftDelete";
}

public static class SoftDeleteQueryFilterExtensions
{
    /// <summary><see cref="ISoftDelete"/> uygulayan tüm kök entity'lere "silinmemiş" filtresi ekler.</summary>
    public static ModelBuilder ApplySoftDeleteQueryFilter(this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;
            if (!typeof(ISoftDelete).IsAssignableFrom(clrType) || entityType.BaseType is not null || entityType.IsOwned())
                continue;

            var parameter = Expression.Parameter(clrType, "e");
            var deletedAt = Expression.Property(parameter, nameof(ISoftDelete.DeletedAt));
            var body = Expression.Equal(deletedAt, Expression.Constant(null, typeof(DateTime?)));
            var lambda = Expression.Lambda(body, parameter);

            modelBuilder.Entity(clrType).HasQueryFilter(QueryFilterNames.SoftDelete, lambda);
        }

        return modelBuilder;
    }

    /// <summary>Sorguda sadece yumuşak silme filtresini kapatır.</summary>
    public static IQueryable<T> IncludeDeleted<T>(this IQueryable<T> query)
        where T : class =>
        query.IgnoreQueryFilters([QueryFilterNames.SoftDelete]);
}
