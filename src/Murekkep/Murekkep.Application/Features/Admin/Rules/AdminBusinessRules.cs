using Core.Application.Rules;
using Core.CrossCuttingConcerns.Exceptions;
using Murekkep.Application.Features.Admin.Constants;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Admin.Rules;

public sealed class AdminBusinessRules(ICompanyRepository companies, IUserRepository users) : BaseBusinessRules
{
    public async Task<Company> GetCompanyAsync(Guid id, bool tracking, CancellationToken cancellationToken) =>
        EnsureExists(await companies.GetAsync(c => c.Id == id, enableTracking: tracking, cancellationToken: cancellationToken),
            "Şirket bulunamadı.");

    /// <summary>Sadece şirket kullanıcıları; admin hesapları bu uçlarla yönetilmez.</summary>
    public async Task<User> GetCompanyUserAsync(Guid id, CancellationToken cancellationToken) =>
        EnsureExists(await users.GetAsync(u => u.Id == id && u.Role == Role.CompanyUser, cancellationToken: cancellationToken),
            "Kullanıcı bulunamadı.");

    /// <summary>E-posta tüm sistemde benzersizdir (giriş e-postayla yapılır).</summary>
    public async Task EnsureEmailUniqueAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = User.NormalizeEmail(email);
        if (await users.AnyAsync(u => u.NormalizedEmail == normalized, withDeleted: true, cancellationToken: cancellationToken))
            throw new ConflictException(AdminErrors.UserEmailExists, "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var.");
    }

    public static void EnsureCompanyActive(Company company)
    {
        if (!company.IsActive)
            throw new BusinessException(AdminErrors.CompanyInactive, "Pasif şirkete kullanıcı eklenemez. Önce şirketi aktifleştirin.");
    }
}
