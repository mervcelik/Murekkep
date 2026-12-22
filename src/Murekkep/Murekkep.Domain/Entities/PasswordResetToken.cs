using Core.Domain.Entities;

namespace Murekkep.Domain.Entities;

/// <summary>"Şifremi unuttum" token'ı: özeti saklanır, tek kullanımlık, kısa ömürlü (30 dk).</summary>
public class PasswordResetToken : Entity<Guid>
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    public Guid UserId { get; set; }
    public User? User { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }

    public bool IsUsable(DateTime utcNow) => UsedAt is null && ExpiresAt > utcNow;
}
