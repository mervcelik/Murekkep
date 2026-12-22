using Core.Domain.Entities;
using Murekkep.Domain.Common;
using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Depodaki dosyanın meta kaydı (02-MIMARI.md §8). Diskteki ad kullanıcıdan gelmez (Guid). <see cref="ExpiresAt"/>
/// boşsa dosya kalıcıdır (resmi fatura PDF'i); doluysa gece temizliğinde silinir.
/// </summary>
public class StoredFile : Entity<Guid>, ITenantEntity
{
    public const int FileNameMaxLength = 255;

    public Guid CompanyId { get; set; }
    public StoredFileKind Kind { get; set; }

    /// <summary>Depo köküne göre göreli yol: {companyId}/{yıl}/{tür}/{guid}.{uzantı}</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>Kullanıcının yüklediği adın temizlenmiş hali (sadece indirirken gösterilir).</summary>
    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
