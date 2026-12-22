using Core.Domain.Entities;
using Murekkep.Domain.Common;
using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Şirketin mail şablonu (tür başına bir kayıt). Kayıt yoksa varsayılan metin kullanılır. Gövde ve imza temizlenmiş
/// (sanitize) HTML'dir; <c>{{Alan}}</c> yer tutucuları gönderimde doldurulur.
/// </summary>
public class MailTemplate : Entity<Guid>, ITenantEntity
{
    public const int SubjectMaxLength = 200;
    public const int BodyMaxLength = 50_000;

    public Guid CompanyId { get; set; }
    public MailTemplateKind Kind { get; set; }

    /// <summary>İmzada boştur.</summary>
    public string? Subject { get; set; }

    public string Body { get; set; } = string.Empty;
}
