using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Templates;

/// <summary>Şablonlarda kullanılabilen <c>{{Alan}}</c> yer tutucuları (01-PROJE-TANIMI.md §11).</summary>
public static class MailPlaceholders
{
    public const string CariUnvan = "CariUnvan";
    public const string FaturaNo = "FaturaNo";
    public const string FaturaTarihi = "FaturaTarihi";
    public const string VadeTarihi = "VadeTarihi";
    public const string GenelToplam = "GenelToplam";
    public const string Yil = "Yil";
    public const string Bakiye = "Bakiye";
    public const string SirketUnvan = "SirketUnvan";

    /// <summary>Şirket logosu (K-068). Sadece gövde ve imzada; gönderimde gömülü resim olur, logo yoksa boş kalır.</summary>
    public const string SirketLogo = "SirketLogo";

    /// <summary>Şablon türünün gövdesinde geçerli yer tutucular. İmza her türün gövdesine eklendiği için ortaktır.</summary>
    public static IReadOnlyList<string> ForBody(MailTemplateKind kind) => kind switch
    {
        MailTemplateKind.Invoice => [CariUnvan, FaturaNo, FaturaTarihi, VadeTarihi, GenelToplam, SirketUnvan, SirketLogo],
        MailTemplateKind.Statement => [CariUnvan, Yil, Bakiye, SirketUnvan, SirketLogo],
        MailTemplateKind.Signature => [SirketUnvan, SirketLogo],
        _ => [],
    };

    /// <summary>Konu düz metindir; logo konuda kullanılamaz.</summary>
    public static IReadOnlyList<string> ForSubject(MailTemplateKind kind) =>
        ForBody(kind).Where(p => p != SirketLogo).ToList();

    public static MailTemplateKind KindOf(MailKind kind) => kind switch
    {
        MailKind.Invoice => MailTemplateKind.Invoice,
        MailKind.Statement => MailTemplateKind.Statement,
        _ => MailTemplateKind.Signature,
    };
}
