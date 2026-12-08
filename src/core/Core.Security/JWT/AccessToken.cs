namespace Core.Security.JWT;

/// <summary>Üretilen erişim token'ı ve bitiş zamanı (UTC).</summary>
public sealed record AccessToken(string Token, DateTime ExpiresAt);
