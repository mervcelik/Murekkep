using System.Text.Json;
using System.Threading.RateLimiting;
using Core.CrossCuttingConcerns.Exceptions;

namespace Murekkep.WebAPI.Security;

/// <summary>
/// Kaba kuvvete karşı hız sınırı (K-052; hesap kilitleme yok). Giriş ve şifre uçlarında IP başına,
/// giriş ve "şifremi unuttum"da ayrıca e-posta başına sabit pencere. Aşılınca <c>429 TOO_MANY_REQUESTS</c>.
/// </summary>
public sealed class AuthRateLimitOptions
{
    public const string SectionName = "RateLimiting:Auth";

    public int PerIpPermitLimit { get; set; } = 30;
    public int PerIpWindowSeconds { get; set; } = 60;
    public int PerEmailPermitLimit { get; set; } = 10;
    public int PerEmailWindowSeconds { get; set; } = 900;
}

public static class AuthRateLimiting
{
    public const string ErrorCode = "TOO_MANY_REQUESTS";
    private const string EmailItemKey = "ratelimit:email";

    private static readonly string[] LimitedPaths =
        ["/api/v1/auth/login", "/api/v1/auth/refresh", "/api/v1/auth/forgot-password", "/api/v1/auth/reset-password"];

    private static readonly string[] EmailPaths = ["/api/v1/auth/login", "/api/v1/auth/forgot-password"];

    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(AuthRateLimitOptions.SectionName).Get<AuthRateLimitOptions>() ?? new AuthRateLimitOptions();

        services.AddRateLimiter(o =>
        {
            var perIp = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsLimited(context, LimitedPaths)
                    ? RateLimitPartition.GetFixedWindowLimiter("ip:" + ClientIp(context), _ => Window(options.PerIpPermitLimit, options.PerIpWindowSeconds))
                    : RateLimitPartition.GetNoLimiter(string.Empty));

            var perEmail = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsLimited(context, EmailPaths) && context.Items[EmailItemKey] is string email
                    ? RateLimitPartition.GetFixedWindowLimiter("email:" + email, _ => Window(options.PerEmailPermitLimit, options.PerEmailWindowSeconds))
                    : RateLimitPartition.GetNoLimiter(string.Empty));

            o.GlobalLimiter = PartitionedRateLimiter.CreateChained(perIp, perEmail);
            o.OnRejected = (context, _) =>
            {
                TimeSpan? retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait) ? wait : null;
                return new ValueTask(ProblemResponses.WriteAsync(context.HttpContext,
                    new BusinessException(ErrorCode, "Çok fazla deneme yaptınız. Lütfen biraz bekleyip tekrar deneyin.",
                        StatusCodes.Status429TooManyRequests), retryAfter));
            };
        });

        return services;
    }

    /// <summary>
    /// E-posta bazlı sınır için istek gövdesindeki <c>email</c> alanını okur (gövde tekrar okunabilir kalır).
    /// UseRateLimiter'dan önce çağrılmalı.
    /// </summary>
    public static IApplicationBuilder UseAuthRateLimiting(this IApplicationBuilder app)
    {
        app.Use(async (context, next) =>
        {
            if (IsLimited(context, EmailPaths) && context.Request.ContentLength is > 0 and < 16_384)
            {
                context.Request.EnableBuffering();
                try
                {
                    using var document = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted);
                    if (document.RootElement.ValueKind == JsonValueKind.Object
                        && TryGetEmail(document.RootElement, out var email))
                    {
                        context.Items[EmailItemKey] = email.Trim().ToLowerInvariant();
                    }
                }
                catch (JsonException)
                {
                    // Bozuk gövde: model bağlama zaten 400 döner.
                }
                finally
                {
                    context.Request.Body.Position = 0;
                }
            }

            await next(context);
        });

        return app.UseRateLimiter();
    }

    private static bool TryGetEmail(JsonElement root, out string email)
    {
        foreach (var property in root.EnumerateObject())
        {
            if (property.Name.Equals("email", StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind == JsonValueKind.String)
            {
                email = property.Value.GetString() ?? string.Empty;
                return email.Length > 0;
            }
        }

        email = string.Empty;
        return false;
    }

    private static bool IsLimited(HttpContext context, string[] paths) =>
        HttpMethods.IsPost(context.Request.Method)
        && paths.Any(p => context.Request.Path.Equals(p, StringComparison.OrdinalIgnoreCase));

    private static string ClientIp(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static FixedWindowRateLimiterOptions Window(int permitLimit, int seconds) => new()
    {
        PermitLimit = permitLimit,
        Window = TimeSpan.FromSeconds(seconds),
        QueueLimit = 0,
        AutoReplenishment = true,
    };
}
