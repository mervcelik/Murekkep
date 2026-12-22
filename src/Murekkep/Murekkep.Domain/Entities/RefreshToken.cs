using Core.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Refresh token kaydı. Token'ın kendisi değil SHA-256 özeti saklanır. Her kullanımda rotasyon yapılır;
/// aynı girişten doğan token'lar aynı <see cref="FamilyId"/>'yi taşır. İptal edilmiş (yerine yenisi verilmiş)
/// bir token tekrar gelirse aile komple iptal edilir.
/// </summary>
public class RefreshToken : Entity<Guid>
{
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public Guid FamilyId { get; set; }
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// "Beni hatırla" (K-063). true: kalıcı cookie, ömür her rotasyonda uzar. false: oturum çerezi,
    /// bitiş girişte belirlenir ve rotasyonda aynen taşınır.
    /// </summary>
    public bool IsPersistent { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedReason { get; set; }

    /// <summary>Rotasyonla yerine verilen token. Doluysa bu token "kullanılmış"tır.</summary>
    public Guid? ReplacedById { get; set; }

    public string? CreatedByIp { get; set; }
    public ClientType ClientType { get; set; }

    public bool IsActive(DateTime utcNow) => RevokedAt is null && ExpiresAt > utcNow;

    public void Revoke(DateTime utcNow, string reason)
    {
        if (RevokedAt is not null) return;
        RevokedAt = utcNow;
        RevokedReason = reason;
    }
}

public static class RefreshTokenRevokeReasons
{
    public const string Rotated = "rotated";
    public const string Logout = "logout";
    public const string ReuseDetected = "reuse-detected";
    public const string PasswordChanged = "password-changed";
    public const string UserDeactivated = "user-deactivated";
}
