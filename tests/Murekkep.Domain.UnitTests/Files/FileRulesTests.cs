using Murekkep.Domain.Enums;
using Murekkep.Domain.Files;

namespace Murekkep.Domain.UnitTests.Files;

public sealed class FileRulesTests
{
    private static readonly DateTime Created = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(StoredFileKind.Statement, 7)]
    [InlineData(StoredFileKind.Zip, 7)]
    [InlineData(StoredFileKind.ImportXml, 30)]
    [InlineData(StoredFileKind.ImportExcel, 30)]
    public void Gecici_dosyalarin_suresi_K021_tablosuna_gore(StoredFileKind kind, int days) =>
        FileRetention.ExpiresAt(kind, Created).Should().Be(Created.AddDays(days));

    [Theory]
    [InlineData(StoredFileKind.OfficialInvoicePdf)]
    [InlineData(StoredFileKind.CompanyLogo)]
    public void Resmi_pdf_ve_logo_kalicidir(StoredFileKind kind) => FileRetention.ExpiresAt(kind, Created).Should().BeNull();

    [Fact]
    public void Yuklenen_ad_yol_parcalarindan_arindirilir()
    {
        var backslash = (char)92;
        FileNames.SanitizeUploaded("../../etc/passwd", "x").Should().Be("passwd");
        FileNames.SanitizeUploaded(string.Join(backslash, "..", "..", "Windows", "kötü.pdf"), "x").Should().Be("kötü.pdf");
        FileNames.SanitizeUploaded("..", "varsayilan.pdf").Should().Be("varsayilan.pdf");
        FileNames.SanitizeUploaded("a<b>c:d|e?.pdf", "x").Should().Be("abcde.pdf");
        FileNames.SanitizeUploaded(null, "logo.png").Should().Be("logo.png");
    }

    [Fact]
    public void Yuklenen_ad_Turkce_karakterleri_korur_ve_uzun_ad_kisaltilir()
    {
        FileNames.SanitizeUploaded("Çağ Şirketi İşlem Ğüö.pdf", "x").Should().Be("Çağ Şirketi İşlem Ğüö.pdf");
        var longName = new string('a', 400) + ".pdf";
        var result = FileNames.SanitizeUploaded(longName, "x");
        result.Should().HaveLength(FileNames.MaxLength).And.EndWith(".pdf");
    }

    [Theory]
    [InlineData("Çağ Gıda / A.Ş.", "Cag-Gida-A-S")]
    [InlineData("İŞÇİ ÖĞÜT ltd", "ISCI-OGUT-ltd")]
    [InlineData("../../gizli", "gizli")]
    [InlineData("   ", "dosya")]
    [InlineData("***", "dosya")]
    public void Uretilen_ad_ASCII_ve_guvenli(string input, string expected) => FileNames.Slug(input).Should().Be(expected);

    [Fact]
    public void Uretilen_ad_en_fazla_100_karakter()
    {
        var slug = FileNames.Slug(string.Join(' ', Enumerable.Repeat("Uzun Ünvanlı Şirket", 20)));
        slug.Length.Should().BeLessThanOrEqualTo(FileNames.MaxStemLength);
        slug.Should().NotEndWith("-").And.StartWith("Uzun-Unvanli-Sirket");
    }
}
