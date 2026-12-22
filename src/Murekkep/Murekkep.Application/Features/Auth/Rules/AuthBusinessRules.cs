using Core.Application.Rules;
using Core.CrossCuttingConcerns.Exceptions;
using Core.Security.Hashing;
using Murekkep.Application.Features.Auth.Constants;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Auth.Rules;

public sealed class AuthBusinessRules(IPasswordHasher passwordHasher, ICompanyRepository companies) : BaseBusinessRules
{
    // Kullanıcı yoksa da bir şifre doğrulaması yapılır; yanıt süresinden e-postanın kayıtlı olup olmadığı anlaşılmasın.
    private static readonly Lazy<string> DummyHash = new(() => new PasswordHasher().Hash("dummy-password-1"));

    /// <summary>
    /// Kimlik bilgilerini doğrular. Yanlış e-posta ve yanlış şifre aynı hatayı verir.
    /// </summary>
    /// <returns>Şifre eski parametrelerle özetlenmişse true (yeniden özetlenmeli).</returns>
    public bool EnsureCredentialsValid(User? user, string password)
    {
        var result = passwordHasher.Verify(user?.PasswordHash ?? DummyHash.Value, password);
        if (user is null || result == PasswordVerification.Failed)
            throw new UnauthorizedException("E-posta veya şifre hatalı.", AuthErrors.InvalidCredentials);

        return result == PasswordVerification.SuccessRehashNeeded;
    }

    /// <summary>Kullanıcı ve (şirket kullanıcısıysa) şirketi aktif olmalı. Şirketi döner.</summary>
    public async Task<Company?> EnsureCanSignInAsync(User user, CancellationToken cancellationToken)
    {
        if (!user.IsActive)
            throw new UnauthorizedException("Hesabınız pasif durumda. Yöneticinize başvurun.", AuthErrors.UserInactive);

        if (user.Role != Role.CompanyUser)
            return null;

        var company = user.CompanyId is { } companyId
            ? await companies.GetAsync(c => c.Id == companyId, enableTracking: false, cancellationToken: cancellationToken)
            : null;

        if (company is not { IsActive: true })
            throw new UnauthorizedException("Şirketinizin hesabı pasif durumda. Yöneticinize başvurun.", AuthErrors.CompanyInactive);

        return company;
    }

    public void EnsureCurrentPasswordValid(User user, string currentPassword)
    {
        if (passwordHasher.Verify(user.PasswordHash, currentPassword) == PasswordVerification.Failed)
            throw new ValidationException("currentPassword", "Mevcut şifre hatalı.");
    }

    public void EnsureNewPasswordDifferent(User user, string newPassword)
    {
        if (passwordHasher.Verify(user.PasswordHash, newPassword) != PasswordVerification.Failed)
            throw new ValidationException("newPassword", "Yeni şifre mevcut şifreyle aynı olamaz.");
    }

    public static UnauthorizedException InvalidRefreshToken() =>
        new("Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.", AuthErrors.InvalidRefreshToken);
}
