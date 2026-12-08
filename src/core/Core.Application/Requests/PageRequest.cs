namespace Core.Application.Requests;

/// <summary>Liste uçlarının sayfalama parametreleri (<c>?page=1&amp;pageSize=20</c>). Sayfa 1'den başlar.</summary>
public sealed record PageRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;

    /// <summary>Geçersiz değerleri güvenli aralığa çeker: sayfa ≥ 1, 1 ≤ boyut ≤ <see cref="MaxPageSize"/>.</summary>
    public PageRequest Normalize() => this with
    {
        Page = Math.Max(1, Page),
        PageSize = Math.Clamp(PageSize, 1, MaxPageSize),
    };
}
