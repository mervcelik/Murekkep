using Core.Mailing;

namespace Murekkep.Infrastructure.Email;

/// <summary>
/// Uygulamanın kendi SMTP hesabı (K-025). Ortam değişkenleri: <c>SystemMail__Host</c>, <c>SystemMail__Port</c>,
/// <c>SystemMail__Security</c> (None|SslOnConnect|StartTls), <c>SystemMail__Username</c>, <c>SystemMail__Password</c>,
/// <c>SystemMail__FromName</c>, <c>SystemMail__FromAddress</c>.
/// </summary>
public sealed class SystemMailOptions
{
    public const string SectionName = "SystemMail";

    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromName { get; set; } = "Mürekkep";
    public string? FromAddress { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);

    public SmtpSettings ToSettings() => new(Host!, Port, Security, Username, Password, FromName, FromAddress!);
}

/// <summary>Web uygulamasının adresi (mail bağlantıları için): <c>App__WebBaseUrl</c>.</summary>
public sealed class AppUrlOptions
{
    public const string SectionName = "App";

    public string WebBaseUrl { get; set; } = "http://localhost:5173";
}
