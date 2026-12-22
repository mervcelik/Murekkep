using Microsoft.AspNetCore.Http;
using Murekkep.Application.Services.Abstractions;

namespace Murekkep.Infrastructure.Security;

/// <summary>Kullanıcı bilgisini HTTP isteğindeki doğrulanmış token claim'lerinden okur.</summary>
/// <remarks>Arka plan işinde kiracı <see cref="JobTenantContext"/>'ten gelir.</remarks>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor, JobTenantContext jobTenant) : ICurrentUser, IRequestInfo
{
    private System.Security.Claims.ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId => ReadGuid(AppClaimTypes.UserId);

    public Guid? CompanyId => jobTenant.CompanyId ?? ReadGuid(AppClaimTypes.CompanyId);

    public string? Role => IsAuthenticated ? Principal!.FindFirst(AppClaimTypes.Role)?.Value : null;

    public string? IpAddress => httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    private Guid? ReadGuid(string claimType) =>
        IsAuthenticated && Guid.TryParse(Principal!.FindFirst(claimType)?.Value, out var id) ? id : null;
}
