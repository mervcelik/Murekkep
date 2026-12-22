using Murekkep.Application.Features.Mail.Commands.UpdateMailTemplate;
using Murekkep.Application.Features.Mail.Templates;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.UnitTests.Features.Mail;

/// <summary>Faz 9: şablon motoru — yer tutucular, HTML-encode, bilinmeyen yer tutucu doğrulaması.</summary>
public sealed class MailTemplateTests
{
    private static readonly Company Company = new() { Title = "Örnek Ticaret A.Ş." };

    private static Invoice Invoice() => new()
    {
        InvoiceNo = "SAT2026-0042",
        InvoiceDate = new DateOnly(2026, 12, 10),
        DueDate = new DateOnly(2027, 1, 9),
        GrandTotal = 12345.6m,
    };

    [Theory]
    [InlineData(MailTemplateKind.Invoice)]
    [InlineData(MailTemplateKind.Statement)]
    [InlineData(MailTemplateKind.Signature)]
    public void Varsayilan_sablonlar_sadece_gecerli_yer_tutucular_kullanir(MailTemplateKind kind)
    {
        var (subject, body) = DefaultMailTemplates.For(kind);
        MailTemplateRenderer.Unknown(subject, MailPlaceholders.ForSubject(kind)).Should().BeEmpty();
        MailTemplateRenderer.Unknown(body, MailPlaceholders.ForBody(kind)).Should().BeEmpty();
    }

    [Fact]
    public void Fatura_sablonunun_tum_yer_tutuculari_dolar()
    {
        var values = MailValues.ForInvoice(Company, Invoice(), "Deniz Gıda");
        const string template = "{{CariUnvan}}|{{FaturaNo}}|{{FaturaTarihi}}|{{VadeTarihi}}|{{GenelToplam}}|{{SirketUnvan}}";

        MailTemplateRenderer.RenderHtml(template, values)
            .Should().Be("Deniz Gıda|SAT2026-0042|10.12.2026|09.01.2027|12.345,60 ₺|Örnek Ticaret A.Ş.");
        MailTemplateRenderer.Placeholders(MailTemplateRenderer.RenderHtml(DefaultMailTemplates.For(MailTemplateKind.Invoice).Body, values))
            .Should().BeEmpty();
    }

    [Fact]
    public void Ekstre_degerleri_ve_bakiye_yonu()
    {
        var values = MailValues.ForStatement(Company, "Deniz", 2026, -1500m);
        MailTemplateRenderer.RenderText("{{Yil}} {{Bakiye}} {{CariUnvan}}", values).Should().Be("2026 1.500,00 ₺ (A) Deniz");
        MailValues.Balance(250.5m).Should().Be("250,50 ₺ (B)");
        MailValues.Balance(0).Should().Be("0,00 ₺");
        MailValues.Date(null).Should().Be("-");
    }

    [Fact]
    public void Govdede_degerler_HTML_encode_edilir_konuda_edilmez()
    {
        var values = MailValues.ForInvoice(Company, Invoice(), "<script>alert('x')</script> & Ortak");

        MailTemplateRenderer.RenderHtml("<p>Sayın {{CariUnvan}}</p>", values)
            .Should().Be("<p>Sayın &lt;script&gt;alert(&#x27;x&#x27;)&lt;/script&gt; &amp; Ortak</p>");
        MailTemplateRenderer.RenderText("Fatura\r\n{{CariUnvan}}", values).Should().Be("Fatura <script>alert('x')</script> & Ortak");
    }

    [Fact]
    public void Yer_tutucu_buyuk_kucuk_harf_ve_bosluk_duyarsiz_bilinmeyen_oldugu_gibi_kalir()
    {
        var values = MailValues.Company(Company);
        MailTemplateRenderer.RenderHtml("{{ sirketunvan }} {{Bilinmeyen}}", values).Should().Be("Örnek Ticaret A.Ş. {{Bilinmeyen}}");
        MailTemplateRenderer.Unknown("{{SirketUnvan}} {{faturano}} {{Foo}} {{Foo}}", MailPlaceholders.ForBody(MailTemplateKind.Statement))
            .Should().Equal("faturano", "Foo");
    }

    [Fact]
    public void Logo_ham_HTML_olarak_yerlestirilir()
    {
        MailTemplateRenderer.RenderHtml("<p>{{SirketLogo}} {{SirketUnvan}}</p>", MailValues.Company(Company),
                new Dictionary<string, string> { [MailPlaceholders.SirketLogo] = "<img src=\"cid:sirket-logo\">" })
            .Should().Be("<p><img src=\"cid:sirket-logo\"> Örnek Ticaret A.Ş.</p>");
    }

    [Fact]
    public void Sablon_kaydinda_bilinmeyen_yer_tutucu_dogrulama_hatasi()
    {
        var validator = new UpdateMailTemplateCommandValidator();

        var result = validator.Validate(new UpdateMailTemplateCommand(MailTemplateKind.Statement, "{{Yil}} {{FaturaNo}}", "<p>{{Bakiye}} {{X}}</p>"));
        result.Errors.Should().Contain(e => e.PropertyName == "Subject" && e.ErrorMessage.Contains("{{FaturaNo}}"));
        result.Errors.Should().Contain(e => e.PropertyName == "Body" && e.ErrorMessage.Contains("{{X}}"));

        validator.Validate(new UpdateMailTemplateCommand(MailTemplateKind.Invoice, "{{FaturaNo}} {{SirketLogo}}", "<p>x</p>"))
            .Errors.Should().ContainSingle(e => e.PropertyName == "Subject", "logo konuda kullanılamaz");
        validator.Validate(new UpdateMailTemplateCommand(MailTemplateKind.Signature, null, "<p>{{SirketLogo}} {{SirketUnvan}}</p>"))
            .IsValid.Should().BeTrue();
    }
}
