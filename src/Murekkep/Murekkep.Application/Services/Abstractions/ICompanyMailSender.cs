using Murekkep.Domain.Enums;

namespace Murekkep.Application.Services.Abstractions;

/// <summary>Şirketin SMTP hesabı; şifre çözülmüş haldedir, loglanmaz ve saklanmaz.</summary>
public sealed record CompanySmtp(
    string Host,
    int Port,
    MailSecurity Security,
    string? Username,
    string? Password,
    string FromName,
    string FromAddress)
{
    public override string ToString() => $"{Host}:{Port} ({Security}) {FromAddress}";
}

public sealed record OutgoingAttachment(string FileName, string ContentType, byte[] Content);

/// <summary>Gövdede <c>cid:ContentId</c> ile gösterilen gömülü resim (şirket logosu).</summary>
public sealed record OutgoingInlineImage(string ContentId, string ContentType, byte[] Content);

public sealed record OutgoingMail(
    IReadOnlyList<string> To,
    IReadOnlyList<string> Bcc,
    string Subject,
    string HtmlBody,
    IReadOnlyList<OutgoingAttachment> Attachments,
    IReadOnlyList<OutgoingInlineImage> InlineImages);

/// <summary>
/// Şirket mailini şirketin kendi SMTP hesabıyla gönderir (Infrastructure: MailKit). Her hata
/// <see cref="MailDeliveryException"/> olarak, kullanıcıya gösterilebilir Türkçe mesajla fırlatılır.
/// </summary>
public interface ICompanyMailSender
{
    Task SendAsync(CompanySmtp smtp, OutgoingMail mail, CancellationToken cancellationToken = default);
}

/// <summary>Gönderim hatası. <see cref="IsTransient"/>: tekrar denemek işe yarayabilir (bağlantı, zaman aşımı).</summary>
public sealed class MailDeliveryException(string message, bool isTransient, Exception? inner = null) : Exception(message, inner)
{
    public bool IsTransient { get; } = isTransient;
}
