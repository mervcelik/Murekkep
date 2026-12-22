using Microsoft.AspNetCore.Identity;

namespace Core.Security.Hashing;

/// <summary>
/// ASP.NET Core Identity'nin <see cref="PasswordHasher{TUser}"/>'ı (PBKDF2-HMAC-SHA512, 100.000 tur, rastgele tuz)
/// üzerine ince sarmalayıcı. Kullanıcı tipine bağlı değildir.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private static readonly object Owner = new();
    private readonly PasswordHasher<object> _inner = new();

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        return _inner.HashPassword(Owner, password);
    }

    public PasswordVerification Verify(string hash, string password)
    {
        if (string.IsNullOrEmpty(hash) || string.IsNullOrEmpty(password))
            return PasswordVerification.Failed;

        try
        {
            return _inner.VerifyHashedPassword(Owner, hash, password) switch
            {
                PasswordVerificationResult.Success => PasswordVerification.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordVerification.SuccessRehashNeeded,
                _ => PasswordVerification.Failed,
            };
        }
        catch (FormatException)
        {
            return PasswordVerification.Failed;
        }
    }
}
