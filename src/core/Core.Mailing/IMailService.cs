namespace Core.Mailing;

/// <summary>
/// SMTP ile mail gönderimi. SMTP ayarı her çağrıda parametre olarak verilir; böylece aynı servis
/// hem uygulamanın sistem hesabı hem de şirketlerin kendi hesaplarıyla çalışır.
/// MailKit uygulaması Faz 1 (sistem mailleri) ve Faz 9'da (şirket mailleri) eklenecek.
/// </summary>
public interface IMailService
{
    Task SendAsync(SmtpSettings settings, MailMessage message, CancellationToken cancellationToken = default);
}
