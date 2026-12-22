namespace Murekkep.Application.Services.Abstractions;

/// <summary>Bir oturumun (token) hâlâ geçerli olup olmadığı; her istekte çağrılır, sonuç önbelleklenir.</summary>
public sealed record SessionState(bool IsValid, bool MustChangePassword)
{
    public static readonly SessionState Invalid = new(false, false);
}

/// <summary>
/// Token'daki security stamp'i kullanıcının güncel damgasıyla, şirketin aktifliğiyle karşılaştırır.
/// Kullanıcı veya şirket değiştiğinde ilgili önbellek temizlenmelidir (<see cref="InvalidateUser"/>,
/// <see cref="InvalidateCompany"/>).
/// </summary>
public interface ISessionValidator
{
    Task<SessionState> ValidateAsync(Guid userId, string securityStamp, CancellationToken cancellationToken = default);

    void InvalidateUser(Guid userId);

    void InvalidateCompany(Guid companyId);
}
