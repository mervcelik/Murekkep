using Core.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Kullanıcı. Kiracı filtresine tabi değildir (giriş ve admin işlemleri şirketten bağımsız arar);
/// şirket verisine erişim token'daki <c>cid</c> ile sınırlanır. Kullanıcılar silinmez, pasifleştirilir.
/// </summary>
public class User : Entity<Guid>
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>Girildiği gibi (gösterim için).</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Küçük harfe çevrilmiş, benzersiz (giriş ve tekillik kontrolü).</summary>
    public string NormalizedEmail { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;
    public Role Role { get; set; }

    /// <summary>SystemAdmin için null.</summary>
    public Guid? CompanyId { get; set; }

    public Company? Company { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Oturum damgası; token'daki <c>sstamp</c> ile her istekte karşılaştırılır. Değişince
    /// kullanıcının tüm açık oturumları anında düşer.
    /// </summary>
    public string SecurityStamp { get; set; } = NewStamp();

    /// <summary>Geçici şifreyle giriş yapan kullanıcı önce şifresini değiştirmeli (K-051).</summary>
    public bool MustChangePassword { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static User CreateCompanyUser(Guid companyId, string fullName, string email, string passwordHash) => new()
    {
        Id = Guid.CreateVersion7(),
        CompanyId = companyId,
        Role = Role.CompanyUser,
        FullName = fullName.Trim(),
        Email = email.Trim(),
        NormalizedEmail = NormalizeEmail(email),
        PasswordHash = passwordHash,
        MustChangePassword = true,
    };

    public static User CreateSystemAdmin(string fullName, string email, string passwordHash) => new()
    {
        Id = Guid.CreateVersion7(),
        Role = Role.SystemAdmin,
        FullName = fullName.Trim(),
        Email = email.Trim(),
        NormalizedEmail = NormalizeEmail(email),
        PasswordHash = passwordHash,
    };

    /// <summary>Kullanıcı kendi şifresini değiştirdi ya da sıfırlama bağlantısıyla yeniledi.</summary>
    public void SetPasswordByUser(string passwordHash)
    {
        PasswordHash = passwordHash;
        MustChangePassword = false;
        RotateSecurityStamp();
    }

    /// <summary>Admin geçici şifre verdi: tüm oturumlar düşer, ilk girişte değiştirmek zorunlu (K-051).</summary>
    public void SetTemporaryPasswordByAdmin(string passwordHash)
    {
        PasswordHash = passwordHash;
        MustChangePassword = true;
        RotateSecurityStamp();
    }

    public void Deactivate()
    {
        IsActive = false;
        RotateSecurityStamp();
    }

    public void Activate() => IsActive = true;

    public void RotateSecurityStamp() => SecurityStamp = NewStamp();

    private static string NewStamp() => Guid.NewGuid().ToString("N");
}
