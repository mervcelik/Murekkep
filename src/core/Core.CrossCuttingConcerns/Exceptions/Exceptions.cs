using Microsoft.AspNetCore.Http;

namespace Core.CrossCuttingConcerns.Exceptions;

/// <summary>İş kuralı ihlali. Varsayılan 400; durum kodu kurala göre verilebilir (ör. 422).</summary>
public class BusinessException : AppException
{
    public BusinessException(string errorCode, string message, int statusCode = StatusCodes.Status400BadRequest)
        : base(errorCode, message, statusCode) { }

    public override string Title => "İş kuralı ihlali";
}

/// <summary>Kayıt çakışması (ör. aynı vergi numarası). HTTP 409.</summary>
public class ConflictException : AppException
{
    public ConflictException(string errorCode, string message)
        : base(errorCode, message, StatusCodes.Status409Conflict) { }

    public override string Title => "Kayıt çakışması";
}

/// <summary>Kayıt bulunamadı veya erişim yok (başka kiracının kaydı da 404 döner). HTTP 404.</summary>
public class NotFoundException : AppException
{
    public const string DefaultErrorCode = "NOT_FOUND";

    public NotFoundException(string message, string errorCode = DefaultErrorCode)
        : base(errorCode, message, StatusCodes.Status404NotFound) { }

    public override string Title => "Kayıt bulunamadı";
}

/// <summary>Kimliği doğrulanmış kullanıcının bu işleme yetkisi yok. HTTP 403.</summary>
public class AuthorizationException : AppException
{
    public const string DefaultErrorCode = "FORBIDDEN";

    public AuthorizationException(string message, string errorCode = DefaultErrorCode)
        : base(errorCode, message, StatusCodes.Status403Forbidden) { }

    public override string Title => "Yetkisiz işlem";
}

/// <summary>Girdi doğrulama hatası; alan bazlı mesajlar <see cref="Errors"/> içinde. HTTP 400.</summary>
public class ValidationException : AppException
{
    public const string DefaultErrorCode = "VALIDATION_FAILED";

    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base(DefaultErrorCode, "Bir veya daha fazla alan geçersiz.", StatusCodes.Status400BadRequest)
    {
        Errors = errors;
    }

    public ValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] }) { }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public override string Title => "Doğrulama hatası";
}

/// <summary>Kimlik doğrulanamadı (yanlış şifre, geçersiz/süresi dolmuş oturum). HTTP 401.</summary>
public class UnauthorizedException : AppException
{
    public const string DefaultErrorCode = "UNAUTHORIZED";

    public UnauthorizedException(string message, string errorCode = DefaultErrorCode)
        : base(errorCode, message, StatusCodes.Status401Unauthorized) { }

    public override string Title => "Kimlik doğrulanamadı";
}
