using Core.CrossCuttingConcerns.Exceptions;
using Murekkep.Application.Features.Auth.Constants;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Infrastructure.Security;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Middleware;

/// <summary>
/// Doğrulanmış her istekte oturumun hâlâ geçerli olduğunu kontrol eder (02-MIMARI.md §3 "Anında iptal"):
/// token'daki <c>sstamp</c> güncel damgayla aynı mı, kullanıcı ve şirketi aktif mi. Değilse <c>401</c>.
/// Şifresini değiştirmesi gereken kullanıcı sadece izin verilen uçlara erişir (K-051).
/// UseAuthentication'dan sonra, UseAuthorization'dan önce çalışır.
/// </summary>
public sealed class SessionValidationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ISessionValidator validator)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var userIdValue = context.User.FindFirst(AppClaimTypes.UserId)?.Value;
        var stamp = context.User.FindFirst(AppClaimTypes.SecurityStamp)?.Value;
        var state = Guid.TryParse(userIdValue, out var userId) && !string.IsNullOrEmpty(stamp)
            ? await validator.ValidateAsync(userId, stamp, context.RequestAborted)
            : SessionState.Invalid;

        if (!state.IsValid)
        {
            await ProblemResponses.WriteAsync(context, new UnauthorizedException(
                "Oturumunuz sonlandırıldı. Lütfen tekrar giriş yapın.", AuthErrors.SessionInvalid));
            return;
        }

        if (state.MustChangePassword
            && context.GetEndpoint()?.Metadata.GetMetadata<AllowWhenPasswordChangeRequiredAttribute>() is null
            && context.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAllowAnonymous>() is null)
        {
            await ProblemResponses.WriteAsync(context, new AuthorizationException(
                "Devam etmeden önce şifrenizi değiştirmelisiniz.", AuthErrors.PasswordChangeRequired));
            return;
        }

        await next(context);
    }
}
