namespace Core.Persistence.Dynamic;

/// <summary>
/// İstemciden gelen filtre ve sıralama tanımı. Alan adları entity özellik adlarıdır
/// (iç içe: <c>Cari.Unvan</c>); bilinmeyen alan adı <see cref="ArgumentException"/> ile reddedilir.
/// </summary>
public sealed class DynamicQuery
{
    public IReadOnlyList<Sort> Sort { get; init; } = [];
    public Filter? Filter { get; init; }
}

public sealed record Sort(string Field, SortDirection Direction = SortDirection.Asc);

public enum SortDirection
{
    Asc,
    Desc,
}

/// <summary>
/// Tek koşul (<see cref="Field"/> + <see cref="Operator"/> + <see cref="Value"/>) ve/veya
/// <see cref="Logic"/> ile bağlanan alt filtreler.
/// </summary>
public sealed class Filter
{
    public string? Field { get; init; }
    public FilterOperator Operator { get; init; } = FilterOperator.Eq;
    public string? Value { get; init; }
    public FilterLogic Logic { get; init; } = FilterLogic.And;
    public IReadOnlyList<Filter> Filters { get; init; } = [];
}

public enum FilterOperator
{
    Eq,
    Neq,
    Lt,
    Lte,
    Gt,
    Gte,
    Contains,
    StartsWith,
    EndsWith,
    IsNull,
    IsNotNull,
}

public enum FilterLogic
{
    And,
    Or,
}
