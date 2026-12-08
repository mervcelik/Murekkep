namespace Murekkep.Application.Services.Abstractions;

/// <summary>
/// İsteği yapan kullanıcı (token claim'lerinden). Kullanıcısız bağlamlarda (arka plan işleri)
/// <see cref="IsAuthenticated"/> false'tur ve kiracı açıkça verilir.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary><c>sub</c> claim'i.</summary>
    Guid? UserId { get; }

    /// <summary><c>cid</c> claim'i. SystemAdmin token'ında yoktur.</summary>
    Guid? CompanyId { get; }

    /// <summary><c>role</c> claim'i: <c>CompanyUser</c> veya <c>SystemAdmin</c>.</summary>
    string? Role { get; }
}
