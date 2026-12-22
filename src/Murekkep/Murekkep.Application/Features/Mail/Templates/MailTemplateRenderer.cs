using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Text.Unicode;

namespace Murekkep.Application.Features.Mail.Templates;

/// <summary>
/// Basit <c>{{Alan}}</c> şablon motoru (02-MIMARI.md §10). Gövdede değerler HTML-encode edilir (enjeksiyon engeli);
/// değeri verilmeyen yer tutucu olduğu gibi kalır. Alan adları büyük/küçük harf duyarsızdır.
/// </summary>
public static partial class MailTemplateRenderer
{
    /// <summary>Sadece HTML'de anlamı olan karakterler (&lt; &gt; &amp; " ') kodlanır; Türkçe harfler olduğu gibi kalır.</summary>
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

    public static string Encode(string value) => Encoder.Encode(value);

    [GeneratedRegex(@"\{\{\s*([A-Za-z]+)\s*\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderRegex();

    /// <summary>Metindeki yer tutucu adları (tekrarsız, geçtiği sırayla).</summary>
    public static IReadOnlyList<string> Placeholders(string? text) =>
        string.IsNullOrEmpty(text)
            ? []
            : PlaceholderRegex().Matches(text).Select(m => m.Groups[1].Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>İzin verilenler dışındaki yer tutucular.</summary>
    public static IReadOnlyList<string> Unknown(string? text, IEnumerable<string> allowed)
    {
        var set = new HashSet<string>(allowed, StringComparer.OrdinalIgnoreCase);
        return Placeholders(text).Where(p => !set.Contains(p)).ToList();
    }

    /// <summary>
    /// HTML gövde: <paramref name="values"/> HTML-encode edilerek, <paramref name="rawHtml"/> (ör. logo etiketi) olduğu
    /// gibi yerleştirilir.
    /// </summary>
    public static string RenderHtml(
        string html,
        IReadOnlyDictionary<string, string> values,
        IReadOnlyDictionary<string, string>? rawHtml = null) =>
        PlaceholderRegex().Replace(html, m =>
        {
            var name = m.Groups[1].Value;
            if (rawHtml is not null && TryGet(rawHtml, name, out var raw)) return raw;
            return TryGet(values, name, out var value) ? Encoder.Encode(value) : m.Value;
        });

    /// <summary>Düz metin (konu): encode edilmez, satır sonları boşluğa çevrilir.</summary>
    public static string RenderText(string text, IReadOnlyDictionary<string, string> values)
    {
        var rendered = PlaceholderRegex().Replace(text, m => TryGet(values, m.Groups[1].Value, out var v) ? v : m.Value);
        return rendered.ReplaceLineEndings(" ").Trim();
    }

    private static bool TryGet(IReadOnlyDictionary<string, string> map, string name, out string value)
    {
        foreach (var (key, v) in map)
        {
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
            {
                value = v;
                return true;
            }
        }

        value = string.Empty;
        return false;
    }
}
