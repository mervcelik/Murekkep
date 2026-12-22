using Murekkep.Domain.Enums;
using Murekkep.Infrastructure.Security;

namespace Murekkep.WebAPI.Security;

/// <summary>İki rol, iki politika (02-MIMARI.md §3 Yetkilendirme). Şirket içinde rol ayrımı yoktur (K-032).</summary>
public static class AuthorizationPolicies
{
    /// <summary>Şirket uç noktaları: rol CompanyUser ve token'da <c>cid</c> var.</summary>
    public const string CompanyUser = nameof(Role.CompanyUser);

    /// <summary>Admin uç noktaları (<c>/api/v1/admin/*</c>).</summary>
    public const string SystemAdmin = nameof(Role.SystemAdmin);

    public static IServiceCollection AddAppAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(CompanyUser, p => p
                .RequireAuthenticatedUser()
                .RequireRole(nameof(Role.CompanyUser))
                .RequireClaim(AppClaimTypes.CompanyId))
            .AddPolicy(SystemAdmin, p => p
                .RequireAuthenticatedUser()
                .RequireRole(nameof(Role.SystemAdmin)))
            // Politikası belirtilmemiş uç nokta da en az oturum ister; açık uçlar [AllowAnonymous] ile işaretlenir.
            .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        return services;
    }
}
