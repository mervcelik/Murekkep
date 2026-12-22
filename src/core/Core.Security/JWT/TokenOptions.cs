namespace Core.Security.JWT;

/// <summary>
/// JWT ayarları (yapılandırmanın <c>TokenOptions</c> bölümü). İmza anahtarı ortam değişkeninden gelir:
/// <c>TokenOptions__SecurityKey</c>.
/// </summary>
public sealed class TokenOptions
{
    public const string SectionName = "TokenOptions";

    /// <summary>HS256 için en kısa anahtar: 256 bit.</summary>
    public const int MinimumKeyBytes = 32;

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenExpirationMinutes { get; set; } = 15;
    public int RefreshTokenExpirationDays { get; set; } = 14;

    /// <summary>Kalıcı olmayan ("beni hatırla" işaretsiz) oturumun en uzun süresi; rotasyonla uzamaz.</summary>
    public int SessionRefreshTokenExpirationHours { get; set; } = 12;

    /// <summary>Saat farkı toleransı (saniye).</summary>
    public int ClockSkewSeconds { get; set; } = 30;

    /// <summary>HS256 imza anahtarı; UTF-8 olarak en az 32 bayt.</summary>
    public string SecurityKey { get; set; } = string.Empty;

    /// <summary>Eksik/zayıf ayarda uygulama hiç başlamaz.</summary>
    public void EnsureValid()
    {
        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
            throw new InvalidOperationException("TokenOptions:Issuer ve TokenOptions:Audience tanımlı olmalı.");
        if (System.Text.Encoding.UTF8.GetByteCount(SecurityKey) < MinimumKeyBytes)
            throw new InvalidOperationException(
                $"TokenOptions:SecurityKey en az {MinimumKeyBytes} bayt olmalı. TokenOptions__SecurityKey ortam değişkenini ayarlayın.");
        if (AccessTokenExpirationMinutes <= 0 || RefreshTokenExpirationDays <= 0 || SessionRefreshTokenExpirationHours <= 0)
            throw new InvalidOperationException("Token ömürleri pozitif olmalı.");
    }
}
