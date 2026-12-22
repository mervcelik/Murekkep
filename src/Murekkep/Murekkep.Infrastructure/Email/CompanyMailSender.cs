using System.Net;
using System.Net.Sockets;
using Core.Mailing;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Domain.Enums;

namespace Murekkep.Infrastructure.Email;

/// <summary>
/// Şirket SMTP'sine bağlanma kuralları. Şirket kullanıcısı istediği sunucuyu yazabildiği için sunucu iç ağa (SSRF)
/// bağlanmaya zorlanmasın diye özel/yerel adresler ve standart dışı portlar varsayılan olarak kapalıdır.
/// Geliştirme ve testte Mailpit (localhost:1025) için açılır.
/// </summary>
public sealed class CompanyMailOptions
{
    public const string SectionName = "CompanyMail";

    public int[] AllowedPorts { get; set; } = [25, 465, 587, 2525];

    /// <summary>Herhangi bir port (sadece geliştirme/test).</summary>
    public bool AllowAnyPort { get; set; }

    public bool AllowPrivateNetwork { get; set; }
}

/// <summary>Şirket maili: bağlantı kuralı + MailKit + hataların Türkçe, kullanıcıya gösterilebilir mesaja çevrilmesi.</summary>
public sealed class CompanyMailSender(Core.Mailing.IMailService mail, IOptions<CompanyMailOptions> options, ILogger<CompanyMailSender> logger)
    : ICompanyMailSender
{
    public async Task SendAsync(CompanySmtp smtp, OutgoingMail outgoing, CancellationToken cancellationToken = default)
    {
        await EnsureAllowedAsync(smtp, cancellationToken);

        var settings = new SmtpSettings(smtp.Host, smtp.Port, smtp.Security switch
        {
            MailSecurity.SslOnConnect => SmtpSecurity.SslOnConnect,
            MailSecurity.StartTls => SmtpSecurity.StartTls,
            _ => SmtpSecurity.None,
        }, smtp.Username, smtp.Password, smtp.FromName, smtp.FromAddress);

        var message = new MailMessage
        {
            To = outgoing.To.Select(a => new Core.Mailing.MailAddress(a)).ToList(),
            Bcc = outgoing.Bcc.Select(a => new Core.Mailing.MailAddress(a)).ToList(),
            Subject = outgoing.Subject,
            HtmlBody = outgoing.HtmlBody,
            Attachments = outgoing.Attachments.Select(a => new MailAttachment(a.FileName, a.ContentType, a.Content)).ToList(),
            InlineImages = outgoing.InlineImages.Select(i => new MailInlineImage(i.ContentId, i.ContentType, i.Content)).ToList(),
        };

        try
        {
            await mail.SendAsync(settings, message, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation(ex, "SMTP gönderimi başarısız: {Smtp}", smtp);
            throw Translate(ex, smtp);
        }
    }

    private async Task EnsureAllowedAsync(CompanySmtp smtp, CancellationToken cancellationToken)
    {
        var o = options.Value;
        if (!o.AllowAnyPort && !o.AllowedPorts.Contains(smtp.Port))
            throw new MailDeliveryException(
                $"{smtp.Port} portu kullanılamaz. Kullanılabilen portlar: {string.Join(", ", o.AllowedPorts)}.", isTransient: false);

        if (o.AllowPrivateNetwork) return;

        IPAddress[] addresses;
        try
        {
            addresses = IPAddress.TryParse(smtp.Host, out var literal)
                ? [literal]
                : await Dns.GetHostAddressesAsync(smtp.Host, cancellationToken);
        }
        catch (SocketException ex)
        {
            throw new MailDeliveryException($"SMTP sunucusu bulunamadı: {smtp.Host}. Sunucu adını kontrol edin.", isTransient: true, ex);
        }

        if (addresses.Length == 0 || addresses.Any(IsPrivate))
            throw new MailDeliveryException("Bu SMTP sunucusuna bağlanılmasına izin verilmiyor (yerel/özel ağ adresi).", isTransient: false);
    }

    /// <summary>Loopback, özel (RFC 1918), CGNAT, link-local ve benzeri adresler.</summary>
    public static bool IsPrivate(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any)) return true;

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
            return address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6UniqueLocal || address.IsIPv6Multicast;

        var b = address.GetAddressBytes();
        return b[0] switch
        {
            0 or 10 or 127 => true,
            100 => b[1] is >= 64 and <= 127,
            169 => b[1] == 254,
            172 => b[1] is >= 16 and <= 31,
            192 => b[1] == 168 || (b[1] == 0 && b[2] == 0),
            >= 224 => true,
            _ => false,
        };
    }

    private static MailDeliveryException Translate(Exception ex, CompanySmtp smtp) => ex switch
    {
        AuthenticationException => new("SMTP kullanıcı adı veya şifresi kabul edilmedi. Gmail/Outlook için \"uygulama şifresi\" kullanın.",
            isTransient: false, ex),
        SslHandshakeException => new("Güvenli bağlantı kurulamadı. Güvenlik (SSL/STARTTLS) ve port ayarını kontrol edin.",
            isTransient: false, ex),
        SmtpCommandException { ErrorCode: SmtpErrorCode.RecipientNotAccepted } cmd =>
            new($"Alıcı adresi kabul edilmedi: {cmd.Mailbox?.Address}.", isTransient: false, ex),
        SmtpCommandException { ErrorCode: SmtpErrorCode.SenderNotAccepted } =>
            new($"Gönderen adres ({smtp.FromAddress}) sunucu tarafından kabul edilmedi.", isTransient: false, ex),
        SmtpCommandException cmd when (int)cmd.StatusCode >= 500 =>
            new($"SMTP sunucusu maili reddetti: {cmd.Message}", isTransient: false, ex),
        SmtpCommandException cmd => new($"SMTP sunucusu geçici hata verdi: {cmd.Message}", isTransient: true, ex),
        SocketException or TimeoutException or OperationCanceledException or IOException or SmtpProtocolException or ServiceNotConnectedException =>
            new($"SMTP sunucusuna bağlanılamadı ({smtp.Host}:{smtp.Port}). Sunucu, port ve güvenlik ayarını kontrol edin.",
                isTransient: true, ex),
        NotSupportedException => new("SMTP sunucusu bu kimlik doğrulama yöntemini desteklemiyor.", isTransient: false, ex),
        _ => new("Mail gönderilemedi: " + ex.Message, isTransient: true, ex),
    };
}
