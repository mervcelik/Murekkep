using System.Security.Cryptography;
using System.Text;

namespace Core.Security.Tokens;

/// <summary>
/// Refresh ve şifre sıfırlama gibi opak token'lar: kriptografik rastgele değer (istemciye verilir) ve
/// SHA-256 özeti (veritabanında saklanır). Veritabanı sızsa bile özetten token elde edilemez.
/// </summary>
public static class SecureToken
{
    public const int DefaultByteLength = 64;

    /// <summary>URL'de ve cookie'de güvenle taşınabilen (base64url) rastgele değer.</summary>
    public static string Generate(int byteLength = DefaultByteLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(byteLength, 32);
        return Base64UrlEncode(RandomNumberGenerator.GetBytes(byteLength));
    }

    /// <summary>SHA-256 özeti, büyük harf onaltılık (64 karakter).</summary>
    public static string Hash(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
