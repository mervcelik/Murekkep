using Core.Mailing;

namespace Core.UnitTests.Mailing;

public sealed class MailKitMailServiceTests
{
    [Fact]
    public void Mesaj_gonderen_alici_konu_ve_ek_ile_olusturulur()
    {
        var settings = new SmtpSettings("smtp.test", 587, SmtpSecurity.StartTls, "u", "p", "Mürekkep", "no-reply@test");
        var message = new MailMessage
        {
            To = [new MailAddress("a@test", "A")],
            Cc = [new MailAddress("c@test")],
            Subject = "Konu",
            HtmlBody = "<p>Merhaba</p>",
            Attachments = [new MailAttachment("ekstre.pdf", "application/pdf", [1, 2, 3])],
        };

        using var mime = MailKitMailService.BuildMessage(settings, message);

        mime.From.Mailboxes.Single().Address.Should().Be("no-reply@test");
        mime.To.Mailboxes.Single().Address.Should().Be("a@test");
        mime.Cc.Mailboxes.Single().Address.Should().Be("c@test");
        mime.Subject.Should().Be("Konu");
        mime.HtmlBody.Should().Contain("Merhaba");
        mime.Attachments.Should().ContainSingle();
    }

    [Fact]
    public void SmtpSettings_metni_sifreyi_icermez()
    {
        new SmtpSettings("h", 25, SmtpSecurity.None, "kullanici", "gizli", "Ad", "a@test").ToString().Should().NotContain("gizli");
    }
}
