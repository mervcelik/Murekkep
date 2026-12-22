namespace Core.Mailing;

public enum SmtpSecurity
{
    None,
    SslOnConnect,
    StartTls,
}

/// <summary>Gönderimde kullanılacak SMTP hesabı. Şifre burada çözülmüş haldedir; loglanmaz, saklanmaz.</summary>
public sealed record SmtpSettings(
    string Host,
    int Port,
    SmtpSecurity Security,
    string? Username,
    string? Password,
    string FromName,
    string FromAddress)
{
    public override string ToString() => $"{Host}:{Port} ({Security}) {FromAddress}";
}

public sealed record MailAddress(string Address, string? Name = null);

public sealed record MailAttachment(string FileName, string ContentType, byte[] Content);

/// <summary>Gövdede <c>&lt;img src="cid:ContentId"&gt;</c> ile gösterilen gömülü resim (ör. logo).</summary>
public sealed record MailInlineImage(string ContentId, string ContentType, byte[] Content);

public sealed record MailMessage
{
    public required IReadOnlyList<MailAddress> To { get; init; }
    public IReadOnlyList<MailAddress> Cc { get; init; } = [];
    public IReadOnlyList<MailAddress> Bcc { get; init; } = [];
    public required string Subject { get; init; }
    public required string HtmlBody { get; init; }
    public IReadOnlyList<MailAttachment> Attachments { get; init; } = [];
    public IReadOnlyList<MailInlineImage> InlineImages { get; init; } = [];
}
