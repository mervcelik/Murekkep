using System.Linq.Expressions;
using Core.Domain.Entities;
using Core.Persistence.Dynamic;
using Core.Persistence.Paging;
using Core.Persistence.QueryFilters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace Core.Persistence.Repositories;

/// <summary>EF Core ile <see cref="IAsyncRepository{TEntity, TId}"/> uygulaması.</summary>
public class EfRepositoryBase<TEntity, TId, TContext> : IAsyncRepository<TEntity, TId>
    where TEntity : Entity<TId>
    where TId : notnull
    where TContext : DbContext
{
    private readonly TimeProvider _timeProvider;

    public EfRepositoryBase(TContext context, TimeProvider? timeProvider = null)
    {
        Context = context;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    protected TContext Context { get; }

    public IQueryable<TEntity> Query() => Context.Set<TEntity>();

    public async Task<TEntity?> GetAsync(
        Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? include = null,
        bool withDeleted = false,
        bool enableTracking = true,
        CancellationToken cancellationToken = default)
    {
        var query = Build(include, withDeleted, enableTracking);
        return await query.FirstOrDefaultAsync(predicate, cancellationToken);
    }

    public async Task<IPaginate<TEntity>> GetListAsync(
        Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? include = null,
        int page = 1,
        int pageSize = 20,
        bool withDeleted = false,
        bool enableTracking = false,
        CancellationToken cancellationToken = default)
    {
        var query = Build(include, withDeleted, enableTracking);
        if (predicate is not null) query = query.Where(predicate);
        if (orderBy is not null) query = orderBy(query);
        return await query.ToPaginateAsync(page, pageSize, cancellationToken);
    }

    public async Task<IPaginate<TEntity>> GetListByDynamicAsync(
        DynamicQuery dynamic,
        Expression<Func<TEntity, bool>>? predicate = null,
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? include = null,
        int page = 1,
        int pageSize = 20,
        bool withDeleted = false,
        bool enableTracking = false,
        CancellationToken cancellationToken = default)
    {
        var query = Build(include, withDeleted, enableTracking);
        if (predicate is not null) query = query.Where(predicate);
        query = query.ToDynamic(dynamic);
        return await query.ToPaginateAsync(page, pageSize, cancellationToken);
    }

    public async Task<bool> AnyAsync(
        Expression<Func<TEntity, bool>>? predicate = null,
        bool withDeleted = false,
        CancellationToken cancellationToken = default)
    {
        var query = Build(include: null, withDeleted, enableTracking: false);
        return predicate is null
            ? await query.AnyAsync(cancellationToken)
            : await query.AnyAsync(predicate, cancellationToken);
    }

    public async Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await Context.AddAsync(entity, cancellationToken);
        await Context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<IReadOnlyCollection<TEntity>> AddRangeAsync(
        IReadOnlyCollection<TEntity> entities, CancellationToken cancellationToken = default)
    {
        await Context.AddRangeAsync(entities, cancellationToken);
        await Context.SaveChangesAsync(cancellationToken);
        return entities;
    }

    public async Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        Context.Update(entity);
        await Context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<TEntity> DeleteAsync(
        TEntity entity, bool permanent = false, CancellationToken cancellationToken = default)
    {
        if (permanent)
        {
            Context.Remove(entity);
        }
        else
        {
            entity.DeletedAt = _timeProvider.GetUtcNow().UtcDateTime;
            Context.Update(entity);
        }

        await Context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    private IQueryable<TEntity> Build(
        Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? include,
        bool withDeleted,
        bool enableTracking)
    {
        IQueryable<TEntity> query = Context.Set<TEntity>();
        if (!enableTracking) query = query.AsNoTracking();
        if (withDeleted) query = query.IncludeDeleted();
        if (include is not null) query = include(query);
        return query;
    }
}
