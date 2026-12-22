using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Files;

/// <summary>Dosya saklama süreleri (K-021, 02-MIMARI.md §8). <c>null</c>: kalıcı, temizlik işi dokunmaz.</summary>
public static class FileRetention
{
    public static readonly TimeSpan Generated = TimeSpan.FromDays(7);
    public static readonly TimeSpan Imported = TimeSpan.FromDays(30);

    public static DateTime? ExpiresAt(StoredFileKind kind, DateTime createdAtUtc) => kind switch
    {
        StoredFileKind.Statement or StoredFileKind.Zip => createdAtUtc + Generated,
        StoredFileKind.ImportXml or StoredFileKind.ImportExcel => createdAtUtc + Imported,
        StoredFileKind.OfficialInvoicePdf or StoredFileKind.CompanyLogo => null,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
