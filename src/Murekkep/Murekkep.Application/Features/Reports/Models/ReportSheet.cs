namespace Murekkep.Application.Features.Reports.Models;

public enum ReportColumnType
{
    Text = 1,
    Date = 2,
    /// <summary>TL tutar, 2 hane.</summary>
    Money = 3,
    /// <summary>Miktar veya birim fiyat, en fazla 4 hane.</summary>
    Decimal = 4,
    Integer = 5,
    /// <summary>Oran (ör. KDV %20): tam sayı, başlıkta % yazılır.</summary>
    Percent = 6,
}

public sealed record ReportColumn(string Header, ReportColumnType Type);

/// <summary>
/// Excel'e yazılacak rapor (K-071): başlık, filtre bilgisi satırları, sütunlar, satırlar ve opsiyonel toplam satırı.
/// Hücre değerleri: <see cref="string"/>, <see cref="DateOnly"/>, <see cref="decimal"/>, <see cref="int"/> veya null.
/// </summary>
public sealed record ReportSheet(
    string Title,
    IReadOnlyList<string> Info,
    IReadOnlyList<ReportColumn> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    IReadOnlyList<object?>? TotalRow = null);
