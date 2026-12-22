using Core.Domain.Entities;
using Murekkep.Domain.Common;
using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Her gönderim kaydı (alıcı, tarih, durum, hata — 01-PROJE-TANIMI.md §11). Arka plan işi gönderimi bu kayıttan
/// yapar; ek (resmi PDF / ekstre PDF'i) gönderim anında hazırlanır, burada saklanmaz.
/// </summary>
public class MailLog : Entity<Guid>, ITenantEntity
{
    public const int RecipientsMaxLength = 1000;
    public const int SubjectMaxLength = 300;
    public const int ErrorMaxLength = 500;
    public const int MaxAttempts = 3;

    public Guid CompanyId { get; set; }
    public MailKind Kind { get; set; }
    public MailStatus Status { get; set; } = MailStatus.Queued;

    /// <summary>Virgülle ayrılmış alıcılar.</summary>
    public string Recipients { get; set; } = string.Empty;

    /// <summary>Gönderen adres de gizli kopya olarak eklenir (K-080).</summary>
    public bool BccSelf { get; set; }

    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    public Guid? InvoiceId { get; set; }
    public Guid? CariId { get; set; }

    /// <summary>Ekstre mailinde ekstre yılı.</summary>
    public int? Year { get; set; }

    public int Attempts { get; set; }
    public string? Error { get; set; }
    public DateTime? SentAt { get; set; }
}
