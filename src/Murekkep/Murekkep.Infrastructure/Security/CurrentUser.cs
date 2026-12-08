using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Murekkep.Application.Services.Abstractions;

namespace Murekkep.Infrastructure.Security;

/// <summary>Kullanıcı bilgisini HTTP isteğindeki doğrulanmış token claim'lerinden okur.</summary>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public const string UserIdClaim = "sub";
    public const string CompanyIdClaim = "cid";
    public const string RoleClaim = "role";

    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId => ReadGuid(UserIdClaim, ClaimTypes.NameIdentifier);

    public Guid? CompanyId => ReadGuid(CompanyIdClaim);

    public string? Role => IsAuthenticated
        ? Principal!.FindFirst(RoleClaim)?.Value ?? Principal.FindFirst(ClaimTypes.Role)?.Value
        : null;

    private Guid? ReadGuid(params string[] claimTypes)
    {
        if (!IsAuthenticated) return null;
        foreach (var type in claimTypes)
        {
            var value = Principal!.FindFirst(type)?.Value;
            if (Guid.TryParse(value, out var id)) return id;
        }

        return null;
    }
}
