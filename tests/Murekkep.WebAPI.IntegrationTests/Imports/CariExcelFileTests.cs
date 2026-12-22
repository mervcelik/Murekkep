using ClosedXML.Excel;
using Core.CrossCuttingConcerns.Exceptions;
using Murekkep.Application.Features.Imports.CariExcel;
using Murekkep.Infrastructure.Excel;

namespace Murekkep.WebAPI.IntegrationTests.Imports;

/// <summary>Excel okuyucu birim testleri (veritabanı gerekmez).</summary>
public sealed class CariExcelFileTests
{
    private readonly CariExcelFile _excel = new();

    [Theory]
    [InlineData("Ünvan *", "title")]
    [InlineData("UNVAN", "title")]
    [InlineData("  firma adı ", "title")]
    [InlineData("VKN/TCKN", "taxNumber")]
    [InlineData("Vergi No / TCKN *", "taxNumber")]
    [InlineData("e-mail", "email")]
    [InlineData("ŞEHİR", "city")]
    [InlineData("İlçe", "district")]
    [InlineData("Bilinmeyen", null)]
    [InlineData("", null)]
    public void Basliklar_ada_gore_eslenir(string header, string? field) =>
        CariExcelColumns.FieldOf(header).Should().Be(field);

    [Fact]
    public void Ustte_aciklama_satirlari_olsa_da_baslik_bulunur_bos_satirlar_atlanir()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Liste");
        sheet.Cell(1, 1).Value = "Müşteri listesi (2026)";
        sheet.Cell(3, 1).Value = "Telefon";
        sheet.Cell(3, 2).Value = "Vergi No";
        sheet.Cell(3, 3).Value = "Ünvan";
        sheet.Cell(4, 1).Value = 5320000000;
        sheet.Cell(4, 2).Value = "1111111114";
        sheet.Cell(4, 3).Value = "  Deniz Gıda  ";
        sheet.Cell(6, 3).Value = "Bora Yapı";
        sheet.Cell(6, 2).Value = 2222222224;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var rows = _excel.Read(stream);

        rows.Select(r => r.RowNo).Should().Equal(4, 6);
        rows[0].Values.Title.Should().Be("Deniz Gıda");
        rows[0].Values.Phone.Should().Be("5320000000");
        rows[1].Values.TaxNumber.Should().Be("2222222224");
        rows[1].Values.Email.Should().BeNull();
    }

    [Fact]
    public void Sablon_bos_okunursa_bos_liste_hatasi()
    {
        var ex = Assert.Throws<BusinessException>(() => _excel.Read(new MemoryStream(_excel.CreateTemplate())));
        ex.ErrorCode.Should().Be("CARI_EXCEL_EMPTY");
    }
}
