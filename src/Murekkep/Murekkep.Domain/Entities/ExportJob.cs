using Core.Domain.Entities;
using Murekkep.Domain.Common;
using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Arka planda hazırlanan dışa aktarma (02-MIMARI.md §9). Durum <c>GET /exports/{id}</c> ile sorgulanır (web ve mobil
/// için ortak; websocket yok). Hazır dosya <see cref="FileId"/> ile <c>GET /files/{id}</c>'den indirilir.
/// </summary>
public class ExportJob : Entity<Guid>, ITenantEntity
{
    public const int ErrorMaxLength = 500;

    public Guid CompanyId { get; set; }
    public ExportJobKind Kind { get; set; }
    public int Year { get; set; }
    public ExportJobStatus Status { get; set; }

    /// <summary>İşlenen / toplam öğe (ör. cari) sayısı; ilerleme göstergesi için.</summary>
    public int Processed { get; set; }
    public int Total { get; set; }

    public Guid? FileId { get; set; }
    public string? Error { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
