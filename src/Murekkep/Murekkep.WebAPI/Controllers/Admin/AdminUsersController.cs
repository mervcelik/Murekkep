using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Admin.Commands.ResetUserPassword;
using Murekkep.Application.Features.Admin.Commands.SetUserActive;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers.Admin;

[Route("api/v{version:apiVersion}/admin/users")]
[Authorize(Policy = AuthorizationPolicies.SystemAdmin)]
public sealed class AdminUsersController : ApiControllerBase
{
    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new SetUserActiveCommand(id, false), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new SetUserActiveCommand(id, true), cancellationToken);
        return NoContent();
    }

    /// <summary>Yeni geçici şifre: kullanıcının tüm oturumları düşer, ilk girişte şifre değiştirmek zorunlu.</summary>
    [HttpPost("{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id, ResetUserPasswordRequest r, CancellationToken cancellationToken)
    {
        await Mediator.Send(new ResetUserPasswordCommand(id, r.TemporaryPassword), cancellationToken);
        return NoContent();
    }
}
