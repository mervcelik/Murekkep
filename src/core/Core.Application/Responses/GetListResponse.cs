using Core.Persistence.Paging;

namespace Core.Application.Responses;

/// <summary>Sayfalı liste yanıtı: <c>{ items, page, pageSize, totalCount, totalPages, hasPrevious, hasNext }</c>.</summary>
public sealed record GetListResponse<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
    public bool HasPrevious { get; init; }
    public bool HasNext { get; init; }

    public static GetListResponse<T> From<TSource>(IPaginate<TSource> source, Func<TSource, T> map)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(map);
        return new GetListResponse<T>
        {
            Items = source.Items.Select(map).ToList(),
            Page = source.Page,
            PageSize = source.PageSize,
            TotalCount = source.TotalCount,
            TotalPages = source.TotalPages,
            HasPrevious = source.HasPrevious,
            HasNext = source.HasNext,
        };
    }
}
