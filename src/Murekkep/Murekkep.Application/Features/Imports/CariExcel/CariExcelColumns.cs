using System.Globalization;
using System.Text;

namespace Murekkep.Application.Features.Imports.CariExcel;

/// <summary>Cari aktarım şablonunun sütunları. Yüklemede sütunlar sırasından bağımsız olarak <b>başlık adıyla</b> eşlenir.</summary>
public static class CariExcelColumns
{
    public const int MaxRows = 2000;
    public const long MaxFileSize = 5 * 1024 * 1024;
    public const string SheetName = "Cariler";

    public sealed record Column(string Field, string Header, bool Required, string[] Aliases, string Hint);

    public static readonly IReadOnlyList<Column> All =
    [
        new("title", "Ünvan", true, ["Unvan", "Ünvan / Ad Soyad", "Ad Soyad", "Firma", "Firma Adı", "Cari Adı", "Cari"], "Şirket ünvanı veya şahıs adı soyadı"),
        new("taxNumber", "Vergi No / TCKN", true, ["Vergi No", "Vergi Numarası", "VKN", "TCKN", "VKN/TCKN", "Vergi Kimlik No", "TC Kimlik No"], "10 haneli VKN veya 11 haneli TCKN"),
        new("taxOffice", "Vergi Dairesi", false, ["VD"], ""),
        new("email", "E-posta", false, ["Eposta", "E-mail", "Email", "Mail"], "Birden fazlaysa virgülle ayırın"),
        new("phone", "Telefon", false, ["Tel", "Telefon No", "GSM"], ""),
        new("address", "Adres", false, [], ""),
        new("city", "İl", false, ["Şehir", "Sehir"], ""),
        new("district", "İlçe", false, [], ""),
        new("contactPerson", "Yetkili", false, ["Yetkili Kişi", "İlgili Kişi", "İlgili"], ""),
        new("note", "Not", false, ["Notlar", "Açıklama"], ""),
    ];

    /// <summary>Başlığı karşılaştırma için sadeleştirir: Türkçe harfler ASCII'ye, harf/rakam dışı karakterler atılır.</summary>
    public static string NormalizeHeader(string? header)
    {
        if (string.IsNullOrWhiteSpace(header)) return string.Empty;
        var lowered = header.Replace('I', 'ı').Replace('İ', 'i').ToLower(CultureInfo.GetCultureInfo("tr-TR"));
        var sb = new StringBuilder(lowered.Length);
        foreach (var ch in lowered)
        {
            var folded = ch switch { 'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', _ => ch };
            if (char.IsAsciiLetterOrDigit(folded)) sb.Append(folded);
        }

        return sb.ToString();
    }

    /// <summary>Başlık → alan adı; tanınmayan başlıkta null.</summary>
    public static string? FieldOf(string? header)
    {
        var key = NormalizeHeader(header);
        if (key.Length == 0) return null;
        return All.FirstOrDefault(c => NormalizeHeader(c.Header) == key || c.Aliases.Any(a => NormalizeHeader(a) == key))?.Field;
    }
}
