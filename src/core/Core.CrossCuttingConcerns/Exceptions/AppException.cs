namespace Core.CrossCuttingConcerns.Exceptions;

/// <summary>
/// Uygulamanın bilinçli olarak fırlattığı hataların temeli. <see cref="ExceptionMiddleware"/>
/// bunları <see cref="StatusCode"/> ve makine okunur <see cref="ErrorCode"/> ile ProblemDetails'a çevirir.
/// Mesaj son kullanıcıya gösterilebilir olmalıdır.
/// </summary>
public abstract class AppException : Exception
{
    protected AppException(string errorCode, string message, int statusCode, Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }

    /// <summary>Makine okunur hata kodu, ör. <c>CARI_TAX_NUMBER_EXISTS</c>.</summary>
    public string ErrorCode { get; }

    public int StatusCode { get; }

    /// <summary>ProblemDetails başlığı.</summary>
    public abstract string Title { get; }
}
