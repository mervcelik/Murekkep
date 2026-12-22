namespace Murekkep.Application.Features.Mail.Constants;

/// <summary>Mail özelliğinin makine okunur hata kodları (ProblemDetails <c>errorCode</c>).</summary>
public static class MailErrors
{
    public const int UnprocessableStatus = 422;
    public const int TooManyRequestsStatus = 429;

    /// <summary>Fatura mailinin eki sadece resmi PDF'tir (K-024).</summary>
    public const string OfficialPdfRequired = "OFFICIAL_PDF_REQUIRED";

    public const string SettingsRequired = "MAIL_SETTINGS_REQUIRED";
    public const string SendFailed = "MAIL_SEND_FAILED";

    /// <summary>Şirket başına günlük sınır (K-079).</summary>
    public const string DailyLimit = "MAIL_DAILY_LIMIT";

    public const string PasswordUnreadable = "MAIL_PASSWORD_UNREADABLE";

    public const string OfficialPdfRequiredMessage = "Önce resmi PDF'i yükleyin. Fatura mailinin eki faturaya yüklenmiş resmi PDF'tir.";
    public const string SettingsRequiredMessage = "Mail göndermek için önce SMTP ayarlarını girin.";
    public const string LogNotFoundMessage = "Gönderim kaydı bulunamadı.";
}
