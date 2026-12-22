namespace Murekkep.Application.Services.Abstractions;

/// <summary>Veritabanında saklanan sırları (SMTP şifresi) şifreler (Infrastructure: ASP.NET Core Data Protection).</summary>
public interface ISecretProtector
{
    string Protect(string plaintext);

    /// <summary>Çözülemezse (anahtar kaybı) <see cref="System.Security.Cryptography.CryptographicException"/>.</summary>
    string Unprotect(string protectedText);
}
