using Core.CrossCuttingConcerns.Exceptions;
using Core.Security.JWT;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Murekkep.Infrastructure.Security;

namespace Murekkep.WebAPI.Security;

public static class JwtAuthentication
{
    public const string TokenExpiredErrorCode = "TOKEN_EXPIRED";

    /// <summary>
    /// JWT Bearer doğrulaması. Ayarlar eksik/zayıfsa uygulama başlamaz. 401/403 yanıtları da
    /// diğer hatalar gibi ProblemDetails + <c>errorCode</c> döner.
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var tokenOptions = configuration.GetSection(TokenOptions.SectionName).Get<TokenOptions>() ?? new TokenOptions();
        tokenOptions.EnsureValid();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;
                o.TokenValidationParameters = JwtValidation.CreateParameters(tokenOptions, AppClaimTypes.UserId, AppClaimTypes.Role);
                o.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        var expired = context.AuthenticateFailure is SecurityTokenExpiredException;
                        await ProblemResponses.WriteAsync(context.HttpContext, new UnauthorizedException(
                            expired ? "Oturum süresi doldu." : "Bu işlem için giriş yapmalısınız.",
                            expired ? TokenExpiredErrorCode : UnauthorizedException.DefaultErrorCode));
                    },
                    OnForbidden = context => ProblemResponses.WriteAsync(context.HttpContext,
                        new AuthorizationException("Bu işlem için yetkiniz yok.")),
                };
            });

        return services;
    }
}

/// <summary>Middleware'lerden (pipeline dışından) ProblemDetails yazmak için.</summary>
public static class ProblemResponses
{
    public static async Task WriteAsync(HttpContext context, AppException exception, TimeSpan? retryAfter = null)
    {
        var problem = ExceptionMiddleware.CreateProblem(context, exception);
        context.Response.StatusCode = exception.StatusCode;
        if (retryAfter is { } wait)
            context.Response.Headers.RetryAfter = ((int)Math.Ceiling(wait.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: ExceptionMiddleware.ProblemContentType);
    }
}
