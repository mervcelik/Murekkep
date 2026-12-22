using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Domain.Enums;
using Murekkep.Infrastructure.Email;
using Murekkep.Infrastructure.Security;
using NSubstitute;

namespace Murekkep.WebAPI.IntegrationTests;

/// <summary>Faz 9: Infrastructure mail bileşenleri (ağ/veritabanı yok).</summary>
public sealed class MailUnitTests
{
    [Fact]
    public void Smtp_sifresi_sifrelenir_ve_cozulur()
    {
        var protector = new DataProtectionSecretProtector(new EphemeralDataProtectionProvider());
        var encrypted = protector.Protect("gizli-sifre");
        encrypted.Should().NotContain("gizli-sifre");
        protector.Unprotect(encrypted).Should().Be("gizli-sifre");
        protector.Protect("gizli-sifre").Should().NotBe(encrypted, "her şifreleme farklı çıktı üretir");
    }

    [Fact]
    public void Html_temizleme_bicimleri_ve_yer_tutuculari_korur_tehlikeliyi_atar()
    {
        var sanitizer = new MailHtmlSanitizer();
        var html = sanitizer.Sanitize(
            "<p style=\"color:red\" onclick=\"x()\">Sayın <strong>{{CariUnvan}}</strong>, <em>i</em> <u>u</u></p>" +
            "<ul><li>bir</li></ul><a href=\"https://ornek.test\">site</a><a href=\"javascript:alert(1)\">kötü</a>" +
            "<script>alert(1)</script><iframe src=\"https://x\"></iframe><img src=\"x\" onerror=\"alert(1)\">");

        html.Should().Contain("<strong>{{CariUnvan}}</strong>").And.Contain("<em>i</em>").And.Contain("<u>u</u>")
            .And.Contain("<li>bir</li>").And.Contain("href=\"https://ornek.test\"");
        html.Should().NotContain("script").And.NotContain("onclick").And.NotContain("onerror").And.NotContain("javascript")
            .And.NotContain("iframe").And.NotContain("style");
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("10.1.2.3", true)]
    [InlineData("172.20.0.5", true)]
    [InlineData("192.168.1.10", true)]
    [InlineData("169.254.169.254", true)]
    [InlineData("100.64.0.1", true)]
    [InlineData("0.0.0.0", true)]
    [InlineData("::1", true)]
    [InlineData("fd00::1", true)]
    [InlineData("::ffff:10.0.0.1", true)]
    [InlineData("142.250.27.108", false)]
    [InlineData("2a00:1450:4017:80b::200e", false)]
    public void Ozel_ag_adresleri_taninir(string address, bool isPrivate) =>
        CompanyMailSender.IsPrivate(IPAddress.Parse(address)).Should().Be(isPrivate);

    private static CompanyMailSender Sender(CompanyMailOptions options) =>
        new(Substitute.For<Core.Mailing.IMailService>(), Options.Create(options), NullLogger<CompanyMailSender>.Instance);

    private static OutgoingMail Mail => new(["a@b.test"], [], "Konu", "<p>x</p>", [], []);

    [Fact]
    public async Task Yerel_aga_ve_standart_disi_porta_baglanilmaz()
    {
        var sender = Sender(new CompanyMailOptions());

        var local = () => sender.SendAsync(new CompanySmtp("localhost", 587, MailSecurity.StartTls, null, null, "A", "a@b.test"), Mail);
        (await local.Should().ThrowAsync<MailDeliveryException>()).Which.IsTransient.Should().BeFalse();

        var metadata = () => sender.SendAsync(new CompanySmtp("169.254.169.254", 25, MailSecurity.None, null, null, "A", "a@b.test"), Mail);
        await metadata.Should().ThrowAsync<MailDeliveryException>().WithMessage("*izin verilmiyor*");

        var port = () => sender.SendAsync(new CompanySmtp("smtp.ornek.test", 6379, MailSecurity.None, null, null, "A", "a@b.test"), Mail);
        await port.Should().ThrowAsync<MailDeliveryException>().WithMessage("6379 portu kullanılamaz*");
    }
}
