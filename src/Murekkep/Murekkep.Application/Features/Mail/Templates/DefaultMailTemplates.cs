using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Templates;

/// <summary>Şirket şablonu kaydetmediyse kullanılan metinler.</summary>
public static class DefaultMailTemplates
{
    public static (string? Subject, string Body) For(MailTemplateKind kind) => kind switch
    {
        MailTemplateKind.Invoice => (
            "{{FaturaNo}} numaralı faturanız",
            "<p>Sayın {{CariUnvan}},</p>" +
            "<p>{{FaturaTarihi}} tarihli, {{FaturaNo}} numaralı faturanız ektedir. Genel toplam: <strong>{{GenelToplam}}</strong>. " +
            "Vade tarihi: {{VadeTarihi}}.</p>" +
            "<p>İyi çalışmalar dileriz.</p>"),
        MailTemplateKind.Statement => (
            "{{Yil}} yılı cari hesap ekstreniz",
            "<p>Sayın {{CariUnvan}},</p>" +
            "<p>{{Yil}} yılına ait cari hesap ekstreniz ektedir. Yıl sonu bakiyesi: <strong>{{Bakiye}}</strong>.</p>" +
            "<p>Kayıtlarınızla karşılaştırıp mutabakat sağlamanızı rica ederiz.</p>"),
        MailTemplateKind.Signature => (null, "<p>Saygılarımızla,<br>{{SirketUnvan}}</p>"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
