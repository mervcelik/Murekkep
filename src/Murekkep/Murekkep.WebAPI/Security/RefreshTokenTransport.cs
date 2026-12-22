using Murekkep.Application.Features.Auth.Models;
using Murekkep.Domain.Enums;

namespace Murekkep.WebAPI.Security;

/// <summary>
/// Refresh token'ın taşınması (02-MIMARI.md §3): web'de httpOnly + Secure + SameSite=Strict cookie
/// (<c>Path=/api/v1/auth</c>), mobilde istek/yanıt gövdesi. İstemci tipi <c>X-Client-Type</c> başlığından.
/// </summary>
public static class RefreshTokenTransport
{
    public const string CookieName = "murekkep_rt";
    public const string CookiePath = "/api/v1/auth";
    public const string ClientTypeHeader = "X-Client-Type";
    public const string CsrfHeader = "X-Requested-With";

    public static ClientType GetClientType(HttpRequest request) =>
        string.Equals(request.Headers[ClientTypeHeader], "mobile", StringComparison.OrdinalIgnoreCase)
            ? ClientType.Mobile
            : ClientType.Web;

    /// <summary>Web'de cookie, mobilde gövdedeki değer.</summary>
    public static string? Read(HttpRequest request, string? bodyToken) =>
        GetClientType(request) == ClientType.Web ? request.Cookies[CookieName] : bodyToken;

    /// <summary>Cookie kullanan istekte özel başlık zorunlu (CSRF; tarayıcı başka siteden bu başlığı ekleyemez).</summary>
    public static bool HasCsrfHeader(HttpRequest request) => !string.IsNullOrEmpty(request.Headers[CsrfHeader]);

    /// <summary>Web'de token'ı cookie'ye yazıp yanıttan çıkarır; mobilde yanıtta bırakır.</summary>
    public static AuthResponse Write(HttpContext context, AuthResult result)
    {
        if (GetClientType(context.Request) == ClientType.Mobile)
            return new AuthResponse(result.AccessToken, result.AccessTokenExpiresAt, result.RefreshToken, result.RefreshTokenExpiresAt, result.User);

        context.Response.Cookies.Append(CookieName, result.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = CookiePath,
            // "Beni hatırla" işaretsizse oturum çerezi: tarayıcı kapanınca silinir (K-063).
            Expires = result.IsPersistent ? new DateTimeOffset(result.RefreshTokenExpiresAt, TimeSpan.Zero) : null,
            IsEssential = true,
        });
        return new AuthResponse(result.AccessToken, result.AccessTokenExpiresAt, null, null, result.User);
    }

    public static void Clear(HttpContext context) =>
        context.Response.Cookies.Delete(CookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = CookiePath,
        });
}

/// <summary>Giriş/yenileme yanıtı. <c>refreshToken</c> sadece mobil istemcide dolu.</summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string? RefreshToken,
    DateTime? RefreshTokenExpiresAt,
    CurrentUserDto User);
