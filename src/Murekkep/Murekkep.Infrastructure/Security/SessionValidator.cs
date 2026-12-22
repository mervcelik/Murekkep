using Microsoft.Extensions.Caching.Memory;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Enums;

namespace Murekkep.Infrastructure.Security;

/// <summary>
/// Oturum geçerliliği: kullanıcı aktif mi, token'daki damga güncel mi, şirket aktif mi.
/// Kullanıcı ve şirket durumu bellekte önbelleklenir (kısa süreli); değişikliklerde Application
/// katmanı ilgili kaydı önbellekten siler, böylece iptal anında etkili olur.
/// </summary>
public sealed class SessionValidator(IMemoryCache cache, IUserRepository users, ICompanyRepository companies) : ISessionValidator
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    private sealed record UserSnapshot(bool IsActive, string SecurityStamp, Guid? CompanyId, Role Role, bool MustChangePassword);

    public async Task<SessionState> ValidateAsync(Guid userId, string securityStamp, CancellationToken cancellationToken = default)
    {
        var user = await cache.GetOrCreateAsync(UserKey(userId), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            var u = await users.GetAsync(x => x.Id == userId, enableTracking: false, cancellationToken: cancellationToken);
            return u is null ? null : new UserSnapshot(u.IsActive, u.SecurityStamp, u.CompanyId, u.Role, u.MustChangePassword);
        });

        if (user is null || !user.IsActive || !string.Equals(user.SecurityStamp, securityStamp, StringComparison.Ordinal))
            return SessionState.Invalid;

        if (user.Role == Role.CompanyUser)
        {
            if (user.CompanyId is not { } companyId) return SessionState.Invalid;

            var companyActive = await cache.GetOrCreateAsync(CompanyKey(companyId), async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CacheDuration;
                return await companies.AnyAsync(c => c.Id == companyId && c.IsActive, cancellationToken: cancellationToken);
            });
            if (!companyActive) return SessionState.Invalid;
        }

        return new SessionState(true, user.MustChangePassword);
    }

    public void InvalidateUser(Guid userId) => cache.Remove(UserKey(userId));

    public void InvalidateCompany(Guid companyId) => cache.Remove(CompanyKey(companyId));

    private static string UserKey(Guid id) => $"session:user:{id}";

    private static string CompanyKey(Guid id) => $"session:company:{id}";
}
