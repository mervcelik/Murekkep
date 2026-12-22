using Ganss.Xss;


namespace Murekkep.Infrastructure.Email;

/// <summary>
/// Mail gövdesi ve imza için HTML temizleme (K-078): düzenleyicinin ürettiği biçimler (paragraf, kalın, italik, altı
/// çizili, liste, link, resim) kalır; script, stil, olay özellikleri ve izinsiz şemalar atılır.
/// </summary>
public sealed class MailHtmlSanitizer : Murekkep.Application.Services.Abstractions.IHtmlSanitizer
{
    private static readonly string[] Tags =
        ["p", "br", "strong", "b", "em", "i", "u", "s", "a", "ul", "ol", "li", "blockquote", "h2", "h3", "img", "span", "div"];

    private static readonly string[] Attributes = ["href", "src", "alt", "title", "width", "height", "target", "rel"];

    private readonly HtmlSanitizer _sanitizer;

    public MailHtmlSanitizer()
    {
        _sanitizer = new HtmlSanitizer(new HtmlSanitizerOptions
        {
            AllowedTags = new HashSet<string>(Tags, StringComparer.OrdinalIgnoreCase),
            AllowedAttributes = new HashSet<string>(Attributes, StringComparer.OrdinalIgnoreCase),
            AllowedSchemes = new HashSet<string>(["http", "https", "mailto"], StringComparer.OrdinalIgnoreCase),
            UriAttributes = new HashSet<string>(["href", "src"], StringComparer.OrdinalIgnoreCase),
            AllowedCssProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            AllowedAtRules = new HashSet<AngleSharp.Css.Dom.CssRuleType>(),
        });
        _sanitizer.KeepChildNodes = true;
    }

    public string Sanitize(string html) => _sanitizer.Sanitize(html ?? string.Empty).Trim();
}
