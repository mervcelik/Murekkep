namespace Core.Security.Hashing;

public enum PasswordVerification
{
    Failed,
    Success,

    /// <summary>Şifre doğru ama eski parametrelerle özetlenmiş; yeniden özetlenip kaydedilmeli.</summary>
    SuccessRehashNeeded,
}

/// <summary>Şifre özetleme (PBKDF2). Özet; algoritma, tuz ve tur sayısını kendi içinde taşır.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    PasswordVerification Verify(string hash, string password);
}
