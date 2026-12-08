namespace Core.Security.JWT;

/// <summary>
/// JWT ayarları (yapılandırmanın <c>TokenOptions</c> bölümü; imza anahtarı ortam değişkeninden).
/// Token üretimi ve doğrulaması Faz 1'de eklenecek.
/// </summary>
public sealed class TokenOptions
{
    public const string SectionName = "TokenOptions";

    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public int AccessTokenExpirationMinutes { get; init; } = 15;
    public int RefreshTokenExpirationDays { get; init; } = 14;

    /// <summary>HS256 imza anahtarı; en az 256 bit (32 bayt).</summary>
    public string SecurityKey { get; init; } = string.Empty;
}
