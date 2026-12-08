using Microsoft.EntityFrameworkCore;

namespace Core.Persistence.Paging;

/// <summary>Sayfalı liste. <see cref="Page"/> 1'den başlar.</summary>
public interface IPaginate<out T>
{
    IReadOnlyList<T> Items { get; }
    int Page { get; }
    int PageSize { get; }
    int TotalCount { get; }
    int TotalPages { get; }
    bool HasPrevious { get; }
    bool HasNext { get; }
}

public sealed class Paginate<T> : IPaginate<T>
{
    public Paginate(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
    {
        Items = items;
        Page = page;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    public IReadOnlyList<T> Items { get; }
    public int Page { get; }
    public int PageSize { get; }
    public int TotalCount { get; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    public static Paginate<T> Empty(int page, int pageSize) => new([], page, pageSize, 0);
}

public static class PaginateExtensions
{
    public static async Task<IPaginate<T>> ToPaginateAsync<T>(
        this IQueryable<T> source, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        ValidatePaging(page, pageSize);

        var totalCount = await source.CountAsync(cancellationToken);
        if (totalCount == 0)
            return Paginate<T>.Empty(page, pageSize);

        var items = await source
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new Paginate<T>(items, page, pageSize, totalCount);
    }

    public static IPaginate<T> ToPaginate<T>(this IEnumerable<T> source, int page, int pageSize)
    {
        ValidatePaging(page, pageSize);
        var list = source as IReadOnlyCollection<T> ?? source.ToList();
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new Paginate<T>(items, page, pageSize, list.Count);
    }

    private static void ValidatePaging(int page, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
    }
}
