namespace Murekkep.Domain.Enums;

/// <summary>Oturumu açan istemci (<c>X-Client-Type</c> başlığı). Refresh token'ın nerede taşındığını belirler.</summary>
public enum ClientType
{
    /// <summary>Refresh token httpOnly cookie'de.</summary>
    Web = 1,

    /// <summary>Refresh token istek/yanıt gövdesinde.</summary>
    Mobile = 2,
}
