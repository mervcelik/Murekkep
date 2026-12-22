using System.Text;

namespace Murekkep.Domain.Files;

/// <summary>
/// Dosya adı kuralları. Kullanıcıdan gelen ad diske hiç yazılmaz (yol Guid'dir); burada sadece indirirken gösterilen
/// ad üretilir. Yol ayırıcı, <c>..</c>, kontrol ve Windows'ta yasak karakterler atılır.
/// </summary>
public static class FileNames
{
    public const int MaxLength = 255;

    /// <summary>Üretilen dosyalarda (ekstre, ZIP girdisi) ad kısmının en fazla uzunluğu.</summary>
    public const int MaxStemLength = 100;

    private static readonly HashSet<char> Invalid =
        [.. Path.GetInvalidFileNameChars(), '"', '<', '>', '|', ':', '*', '?', '/', '\\'];

    /// <summary>Yüklenen dosyanın adı: sadece son parça kalır, Türkçe karakterler korunur. Boşsa <paramref name="fallback"/>.</summary>
    public static string SanitizeUploaded(string? fileName, string fallback)
    {
        var name = (fileName ?? string.Empty).Replace('\\', '/').Split('/').Last().Trim();
        name = new string(name.Where(c => !char.IsControl(c) && !Invalid.Contains(c)).ToArray()).Trim().Trim('.');
        if (name.Length == 0) name = fallback;
        return name.Length <= MaxLength ? name : name[^MaxLength..];
    }

    /// <summary>
    /// Üretilen dosyanın ad kısmı (uzantısız): Türkçe karakterler ASCII'ye çevrilir (her ZIP/işletim sisteminde aynı
    /// görünsün), harf/rakam dışındakiler tek <c>-</c> olur, en fazla <see cref="MaxStemLength"/> karakter.
    /// </summary>
    public static string Slug(string? text, string fallback = "dosya")
    {
        var builder = new StringBuilder();
        foreach (var c in text ?? string.Empty)
        {
            var mapped = c switch
            {
                'ç' => "c", 'Ç' => "C", 'ğ' => "g", 'Ğ' => "G", 'ı' => "i", 'İ' => "I",
                'ö' => "o", 'Ö' => "O", 'ş' => "s", 'Ş' => "S", 'ü' => "u", 'Ü' => "U",
                _ when char.IsAsciiLetterOrDigit(c) => c.ToString(),
                _ => "-",
            };
            if (mapped == "-" && (builder.Length == 0 || builder[^1] == '-')) continue;
            builder.Append(mapped);
        }

        var slug = builder.ToString().Trim('-');
        if (slug.Length > MaxStemLength) slug = slug[..MaxStemLength].TrimEnd('-');
        return slug.Length == 0 ? fallback : slug;
    }
}
