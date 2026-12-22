using System.Net;
using Core.Mailing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Murekkep.Application.Services.Abstractions;

namespace Murekkep.Infrastructure.Email;

/// <summary>Sistem mailleri (şifre sıfırlama) uygulamanın SMTP hesabından gider.</summary>
public sealed class SystemMailSender(
    IMailService mailService,
    IOptions<SystemMailOptions> mailOptions,
    IOptions<AppUrlOptions> urlOptions,
    ILogger<SystemMailSender> logger) : ISystemMailSender
{
    public const string ResetPasswordPath = "/sifre-sifirla";

    public async Task SendPasswordResetAsync(string email, string fullName, string resetToken, CancellationToken cancellationToken = default)
    {
        var options = mailOptions.Value;
        if (!options.IsConfigured)
        {
            logger.LogWarning("Sistem SMTP ayarı yok (SystemMail__Host/FromAddress); şifre sıfırlama maili gönderilmedi.");
            return;
        }

        var link = $"{urlOptions.Value.WebBaseUrl.TrimEnd('/')}{ResetPasswordPath}?token={Uri.EscapeDataString(resetToken)}";
        var name = WebUtility.HtmlEncode(fullName);
        var href = WebUtility.HtmlEncode(link);

        var message = new MailMessage
        {
            To = [new MailAddress(email, fullName)],
            Subject = "Mürekkep — Şifre sıfırlama",
            HtmlBody = $"""
                <p>Merhaba {name},</p>
                <p>Mürekkep hesabınız için şifre sıfırlama isteği aldık. Yeni şifrenizi belirlemek için aşağıdaki bağlantıya tıklayın.
                Bağlantı <strong>30 dakika</strong> geçerlidir ve bir kez kullanılabilir.</p>
                <p><a href="{href}">Şifremi sıfırla</a></p>
                <p>Bu isteği siz yapmadıysanız bu maili dikkate almayın; şifreniz değişmez.</p>
                <p>Mürekkep</p>
                """,
        };

        await mailService.SendAsync(options.ToSettings(), message, cancellationToken);
        logger.LogInformation("Şifre sıfırlama maili gönderildi.");
    }
}
