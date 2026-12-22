using System.Globalization;
using ClosedXML.Excel;
using Core.CrossCuttingConcerns.Exceptions;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.Imports;
using Murekkep.Application.Features.Imports.CariExcel;
using Murekkep.Application.Services.Abstractions;

namespace Murekkep.Infrastructure.Excel;

/// <summary>Cari aktarım şablonunu üretir ve yüklenen dosyayı okur (ClosedXML).</summary>
public sealed class CariExcelFile : ICariExcelFile
{
    /// <summary>Başlık satırı ilk bu kadar satır içinde aranır (üstte açıklama satırları olabilir).</summary>
    private const int HeaderSearchRows = 10;

    public byte[] CreateTemplate()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet(CariExcelColumns.SheetName);
        for (var i = 0; i < CariExcelColumns.All.Count; i++)
        {
            var column = CariExcelColumns.All[i];
            var cell = sheet.Cell(1, i + 1);
            cell.Value = column.Required ? column.Header + " *" : column.Header;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EEF7");
            if (column.Hint.Length > 0) cell.CreateComment().AddText(column.Hint);

            // Metin biçimi: vergi numarası ve telefondaki baştaki sıfırlar kaybolmasın.
            sheet.Range(2, i + 1, CariExcelColumns.MaxRows + 1, i + 1).Style.NumberFormat.Format = "@";
            sheet.Column(i + 1).Width = column.Field switch { "title" or "address" or "note" => 40, "email" => 30, _ => 18 };
        }

        sheet.SheetView.FreezeRows(1);

        var help = workbook.AddWorksheet("Açıklama");
        help.Cell(1, 1).Value = "Cari aktarım şablonu";
        help.Cell(1, 1).Style.Font.Bold = true;
        string[] lines =
        [
            $"\"{CariExcelColumns.SheetName}\" sayfasını doldurun; her satır bir cari. Başlık satırını silmeyin.",
            "* ile işaretli sütunlar zorunludur.",
            "Vergi No: şirketler için 10 haneli VKN, şahıslar için 11 haneli TCKN.",
            "Sistemde zaten kayıtlı olan bir vergi numarası tekrar eklenemez.",
            $"Tek dosyada en fazla {CariExcelColumns.MaxRows} satır olabilir.",
            "Yükledikten sonra satırları ekranda kontrol edip düzeltebilirsiniz; kayıt siz onaylayınca yapılır.",
        ];
        for (var i = 0; i < lines.Length; i++) help.Cell(i + 3, 1).Value = lines[i];
        help.Column(1).Width = 100;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public IReadOnlyList<CariExcelRow> Read(Stream content)
    {
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(content);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new BusinessException(ImportErrors.ExcelInvalid, "Excel dosyası okunamadı. Dosya bozuk veya .xlsx biçiminde değil.");
        }

        using (workbook)
        {
            var sheet = workbook.Worksheets.FirstOrDefault(w => CariExcelColumns.NormalizeHeader(w.Name) == CariExcelColumns.NormalizeHeader(CariExcelColumns.SheetName))
                ?? workbook.Worksheets.First();
            var used = sheet.RangeUsed();
            if (used is null) throw Empty();

            var lastRow = used.LastRow().RowNumber();
            var lastColumn = used.LastColumn().ColumnNumber();
            var (headerRow, columns) = FindHeader(sheet, Math.Min(lastRow, HeaderSearchRows), lastColumn);

            var rows = new List<CariExcelRow>();
            for (var r = headerRow + 1; r <= lastRow; r++)
            {
                var values = columns.ToDictionary(c => c.Key, c => CellText(sheet.Cell(r, c.Value), c.Key));
                if (values.Values.All(string.IsNullOrWhiteSpace)) continue;
                if (rows.Count == CariExcelColumns.MaxRows)
                    throw new BusinessException(ImportErrors.ExcelTooManyRows,
                        $"Tek dosyada en fazla {CariExcelColumns.MaxRows} cari olabilir. Listeyi birkaç dosyaya bölün.");

                rows.Add(new CariExcelRow(r, new CariInputModel(
                    Get(values, "title") ?? string.Empty,
                    Get(values, "taxNumber") ?? string.Empty,
                    Get(values, "taxOffice"),
                    Get(values, "email"),
                    Get(values, "phone"),
                    Get(values, "address"),
                    Get(values, "city"),
                    Get(values, "district"),
                    Get(values, "contactPerson"),
                    Get(values, "note"))));
            }

            return rows.Count == 0 ? throw Empty() : rows;
        }
    }

    private static (int Row, Dictionary<string, int> Columns) FindHeader(IXLWorksheet sheet, int lastRow, int lastColumn)
    {
        for (var r = 1; r <= lastRow; r++)
        {
            var columns = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var c = 1; c <= lastColumn; c++)
                if (CariExcelColumns.FieldOf(sheet.Cell(r, c).GetString()) is { } field)
                    columns.TryAdd(field, c);

            if (CariExcelColumns.All.Where(x => x.Required).All(x => columns.ContainsKey(x.Field)))
                return (r, columns);
        }

        var required = string.Join(" ve ", CariExcelColumns.All.Where(x => x.Required).Select(x => $"\"{x.Header}\""));
        throw new BusinessException(ImportErrors.ExcelHeaderMissing,
            $"Excel'de {required} başlıkları bulunamadı. Lütfen şablonu indirip kullanın.");
    }

    private static string? CellText(IXLCell cell, string field)
    {
        var value = cell.Value;
        string text;
        if (value.IsNumber)
        {
            text = value.GetNumber().ToString("0.##########", CultureInfo.InvariantCulture);
            // Sayı olarak yazılmış VKN baştaki sıfırını kaybeder (0123456789 → 123456789).
            if (field == "taxNumber" && text.Length == 9 && text.All(char.IsAsciiDigit)) text = "0" + text;
        }
        else if (value.IsDateTime)
            text = value.GetDateTime().ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        else
            text = cell.GetString();

        text = text.Trim();
        return text.Length == 0 ? null : text;
    }

    private static string? Get(Dictionary<string, string?> values, string field) =>
        values.TryGetValue(field, out var v) ? v : null;

    private static BusinessException Empty() =>
        new(ImportErrors.ExcelEmpty, "Excel'de aktarılacak cari satırı yok.");
}
