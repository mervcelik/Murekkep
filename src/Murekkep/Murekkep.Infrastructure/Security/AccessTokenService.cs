using System.Security.Claims;
using Core.Security.JWT;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Domain.Entities;

namespace Murekkep.Infrastructure.Security;

/// <summary>Kullanıcıdan JWT claim'lerini üretir (02-MIMARI.md §3).</summary>
public sealed class AccessTokenService(ITokenHelper tokenHelper) : IAccessTokenService
{
    public AccessToken Create(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var claims = new List<Claim>
        {
            new(AppClaimTypes.UserId, user.Id.ToString()),
            new(AppClaimTypes.Role, user.Role.ToString()),
            new(AppClaimTypes.SecurityStamp, user.SecurityStamp),
        };

        // SystemAdmin token'ında cid bulunmaz.
        if (user.CompanyId is { } companyId)
            claims.Add(new Claim(AppClaimTypes.CompanyId, companyId.ToString()));

        return tokenHelper.CreateToken(claims);
    }
}

public static class AppClaimTypes
{
    public const string UserId = "sub";
    public const string CompanyId = "cid";
    public const string Role = "role";
    public const string SecurityStamp = "sstamp";
}
