using Core.Domain.Entities;
using Murekkep.Domain.Common;
using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Şirketin kendi SMTP hesabı (01-PROJE-TANIMI.md §11); şirket başına bir kayıt. Şifre Data Protection ile
/// şifrelenmiş saklanır ve API yanıtında hiç dönmez (02-MIMARI.md §10).
/// </summary>
public class MailSettings : Entity<Guid>, ITenantEntity
{
    public const int HostMaxLength = 255;
    public const int UsernameMaxLength = 256;
    public const int PasswordMaxLength = 256;
    public const int FromNameMaxLength = 100;
    public const int FromAddressMaxLength = 256;

    public Guid CompanyId { get; set; }
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public MailSecurity Security { get; set; }
    public string? Username { get; set; }

    /// <summary>Şifrelenmiş SMTP şifresi; boşsa kimlik doğrulamasız gönderilir.</summary>
    public string? EncryptedPassword { get; set; }

    public string FromName { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>Gönderim penceresindeki "Bana da gizli kopya gönder" kutucuğunun varsayılanı (K-080).</summary>
    public bool BccSelfByDefault { get; set; }
}
