using Microsoft.Net.Http.Headers;

namespace Murekkep.WebAPI.Middleware;

/// <summary>
/// Her API yanıtına (hata yanıtları dahil) güvenlik başlıklarını ekler (02-MIMARI.md §3). API sadece veri döner;
/// CSP her şeyi kapatır. Arayüzün CSP'si web sunucusundadır (<c>web/security-headers.ts</c>).
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public const string ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

    public Task InvokeAsync(HttpContext context)
    {
        // Yanıt başlarken eklenir: hata middleware'i Response.Clear() çağırsa da başlıklar kaybolmaz.
        context.Response.OnStarting(static state =>
        {
            var headers = ((HttpContext)state).Response.Headers;
            headers[HeaderNames.XContentTypeOptions] = "nosniff";
            headers[HeaderNames.XFrameOptions] = "DENY";
            headers[HeaderNames.ContentSecurityPolicy] = ContentSecurityPolicy;
            headers["Referrer-Policy"] = "no-referrer";
            headers["Cross-Origin-Resource-Policy"] = "same-site";
            // Muhasebe verisi tarayıcı veya ara sunucu önbelleğinde kalmasın.
            if (!headers.ContainsKey(HeaderNames.CacheControl)) headers[HeaderNames.CacheControl] = "no-store";
            return Task.CompletedTask;
        }, context);
        return next(context);
    }
}
