using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Auth.Commands.ChangePassword;
using Murekkep.Application.Features.Auth.Commands.ForgotPassword;
using Murekkep.Application.Features.Auth.Commands.Login;
using Murekkep.Application.Features.Auth.Commands.Logout;
using Murekkep.Application.Features.Auth.Commands.Refresh;
using Murekkep.Application.Features.Auth.Commands.ResetPassword;
using Murekkep.Application.Features.Auth.Models;
using Murekkep.Application.Features.Auth.Queries.GetMe;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>Giriş, oturum yenileme, çıkış ve şifre işlemleri. Kayıt ol ucu yoktur (K-031).</summary>
public sealed class AuthController : ApiControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new LoginCommand(request.Email, request.Password, RefreshTokenTransport.GetClientType(Request), request.RememberMe),
            cancellationToken);
        return RefreshTokenTransport.Write(HttpContext, result);
    }

    /// <summary>Web: token cookie'den okunur, <c>X-Requested-With</c> başlığı zorunlu. Mobil: gövdeden.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest? request, CancellationToken cancellationToken)
    {
        EnsureCsrfHeader();
        var token = RefreshTokenTransport.Read(Request, request?.RefreshToken);
        try
        {
            var result = await Mediator.Send(new RefreshSessionCommand(token, RefreshTokenTransport.GetClientType(Request)), cancellationToken);
            return RefreshTokenTransport.Write(HttpContext, result);
        }
        catch (UnauthorizedException)
        {
            RefreshTokenTransport.Clear(HttpContext);
            throw;
        }
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(RefreshRequest? request, CancellationToken cancellationToken)
    {
        EnsureCsrfHeader();
        await Mediator.Send(new LogoutCommand(RefreshTokenTransport.Read(Request, request?.RefreshToken)), cancellationToken);
        RefreshTokenTransport.Clear(HttpContext);
        return NoContent();
    }

    [HttpGet("me")]
    [AllowWhenPasswordChangeRequired]
    public Task<CurrentUserDto> Me(CancellationToken cancellationToken) =>
        Mediator.Send(new GetMeQuery(), cancellationToken);

    /// <summary>Diğer tüm oturumlar düşer; bu cihaz için yeni oturum döner.</summary>
    [HttpPost("change-password")]
    [AllowWhenPasswordChangeRequired]
    public async Task<ActionResult<AuthResponse>> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new ChangePasswordCommand(
            request.CurrentPassword, request.NewPassword, RefreshTokenTransport.GetClientType(Request),
            RefreshTokenTransport.Read(Request, request.RefreshToken)), cancellationToken);
        return RefreshTokenTransport.Write(HttpContext, result);
    }

    /// <summary>E-posta kayıtlı olsun olmasın aynı yanıt (202).</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await Mediator.Send(new ForgotPasswordCommand(request.Email), cancellationToken);
        return Accepted();
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await Mediator.Send(new ResetPasswordCommand(request.Token, request.NewPassword), cancellationToken);
        return NoContent();
    }

    private void EnsureCsrfHeader()
    {
        if (RefreshTokenTransport.GetClientType(Request) == Domain.Enums.ClientType.Web && !RefreshTokenTransport.HasCsrfHeader(Request))
            throw new BusinessException("CSRF_HEADER_REQUIRED", $"{RefreshTokenTransport.CsrfHeader} başlığı gerekli.");
    }
}
