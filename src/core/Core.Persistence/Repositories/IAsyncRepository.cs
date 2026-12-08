using System.Linq.Expressions;
using Core.Domain.Entities;
using Core.Persistence.Dynamic;
using Core.Persistence.Paging;
using Microsoft.EntityFrameworkCore.Query;

namespace Core.Persistence.Repositories;

/// <summary>
/// Generic repository. Okumalar varsayılan olarak değişiklik takibi olmadan (AsNoTracking) ve
/// yumuşak silinmiş kayıtlar hariç yapılır. Yazma metotları değişiklikleri hemen kaydeder;
/// birden fazla yazmayı tek transaction'a almak için istek <c>ITransactionalRequest</c> ile işaretlenir.
/// </summary>
public interface IAsyncRepository<TEntity, in TId>
    where TEntity : Entity<TId>
    where TId : notnull
{
    /// <summary>Ek sorgu kurmak için kök sorgu (global filtreler uygulanmış).</summary>
    IQueryable<TEntity> Query();

    Task<TEntity?> GetAsync(
        Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? include = null,
        bool withDeleted = false,
        bool enableTracking = true,
        CancellationToken cancellationToken = default);

    Task<IPaginate<TEntity>> GetListAsync(
        Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? include = null,
        int page = 1,
        int pageSize = 20,
        bool withDeleted = false,
        bool enableTracking = false,
        CancellationToken cancellationToken = default);

    Task<IPaginate<TEntity>> GetListByDynamicAsync(
        DynamicQuery dynamic,
        Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? include = null,
        int page = 1,
        int pageSize = 20,
        bool withDeleted = false,
        bool enableTracking = false,
        CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(
        Expression<Func<TEntity, bool>>? predicate = null,
        bool withDeleted = false,
        CancellationToken cancellationToken = default);

    Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TEntity>> AddRangeAsync(
        IReadOnlyCollection<TEntity> entities, CancellationToken cancellationToken = default);

    Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>Varsayılan yumuşak silmedir (<see cref="ISoftDelete.DeletedAt"/> doldurulur).</summary>
    Task<TEntity> DeleteAsync(TEntity entity, bool permanent = false, CancellationToken cancellationToken = default);
}
