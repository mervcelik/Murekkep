using ClosedXML.Excel;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Services.Abstractions;

namespace Murekkep.Infrastructure.Excel;

/// <summary>
/// Raporları .xlsx yazar (ClosedXML, K-071). Sayılar gerçek sayı hücresidir (Excel'de toplanabilir); biçim
/// <c>#,##0.00</c>, ayraçları Excel kullanıcının diline göre gösterir. Başlık satırında filtre ve dondurulmuş bölme vardır.
/// </summary>
public sealed class ExcelReportWriter : IExcelReportWriter
{
    private const int MaxSheetNameLength = 31;
    private const int WidthSampleRows = 500;
    private static readonly char[] InvalidSheetNameChars = ['[', ']', ':', '*', '?', '/', (char)92];

    public byte[] Write(ReportSheet sheet)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(SheetName(sheet.Title));
        var columns = sheet.Columns.Count;

        var row = 1;
        ws.Cell(row, 1).Value = sheet.Title;
        ws.Cell(row, 1).Style.Font.SetBold().Font.SetFontSize(14);
        row++;
        foreach (var line in sheet.Info)
        {
            ws.Cell(row, 1).Value = line;
            ws.Cell(row, 1).Style.Font.SetFontColor(XLColor.FromHtml("#555555"));
            row++;
        }

        row++;
        var headerRow = row;
        for (var c = 0; c < columns; c++)
        {
            var cell = ws.Cell(headerRow, c + 1);
            cell.Value = sheet.Columns[c].Header;
            cell.Style.Font.SetBold()
                .Fill.SetBackgroundColor(XLColor.FromHtml("#E8ECF4"))
                .Border.SetBottomBorder(XLBorderStyleValues.Thin)
                .Alignment.SetWrapText();
            if (IsNumeric(sheet.Columns[c].Type)) cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
        }

        foreach (var values in sheet.Rows)
        {
            row++;
            WriteRow(ws, row, sheet.Columns, values);
        }

        var lastDataRow = row;
        if (sheet.TotalRow is { } total)
        {
            row++;
            WriteRow(ws, row, sheet.Columns, total);
            var range = ws.Range(row, 1, row, columns);
            range.Style.Font.SetBold().Border.SetTopBorder(XLBorderStyleValues.Thin);
        }

        if (lastDataRow > headerRow) ws.Range(headerRow, 1, lastDataRow, columns).SetAutoFilter();
        ws.SheetView.FreezeRows(headerRow);

        for (var c = 0; c < columns; c++)
            ws.Column(c + 1).Width = Width(sheet, c);

        ws.PageSetup.SetPageOrientation(XLPageOrientation.Landscape);
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteRow(IXLWorksheet ws, int row, IReadOnlyList<ReportColumn> columns, IReadOnlyList<object?> values)
    {
        for (var c = 0; c < columns.Count && c < values.Count; c++)
        {
            var cell = ws.Cell(row, c + 1);
            switch (values[c])
            {
                case null:
                    continue;
                case string s:
                    cell.Value = s;
                    break;
                case decimal d:
                    cell.Value = d;
                    break;
                case int i:
                    cell.Value = i;
                    break;
                case DateOnly date:
                    cell.Value = date.ToDateTime(TimeOnly.MinValue);
                    break;
                default:
                    cell.Value = values[c]!.ToString();
                    break;
            }

            if (values[c] is string) continue;
            cell.Style.NumberFormat.Format = columns[c].Type switch
            {
                ReportColumnType.Money => "#,##0.00",
                ReportColumnType.Decimal => "#,##0.00##",
                ReportColumnType.Integer => "0",
                ReportColumnType.Percent => "\"%\"0",
                ReportColumnType.Date => "dd.mm.yyyy",
                _ => cell.Style.NumberFormat.Format,
            };
        }
    }

    private static bool IsNumeric(ReportColumnType type) =>
        type is ReportColumnType.Money or ReportColumnType.Decimal or ReportColumnType.Integer or ReportColumnType.Percent;

    private static double Width(ReportSheet sheet, int column)
    {
        var type = sheet.Columns[column].Type;
        var longest = sheet.Rows.Take(WidthSampleRows)
            .Select(r => column < r.Count ? Length(r[column], type) : 0)
            .DefaultIfEmpty(0)
            .Max();
        if (sheet.TotalRow is { } total && column < total.Count) longest = Math.Max(longest, Length(total[column], type));
        var header = Math.Min(sheet.Columns[column].Header.Length, 24);
        return Math.Clamp(Math.Max(longest, header) + 2, 8, 60);
    }

    private static int Length(object? value, ReportColumnType type) => value switch
    {
        null => 0,
        string s => s.Length,
        DateOnly => 10,
        decimal d => d.ToString("#,##0.00##", System.Globalization.CultureInfo.InvariantCulture).Length,
        _ => value.ToString()?.Length ?? 0,
    };

    private static string SheetName(string title)
    {
        var clean = new string(title.Select(ch => InvalidSheetNameChars.Contains(ch) ? '-' : ch).ToArray()).Trim('\'', ' ');
        if (clean.Length == 0) clean = "Rapor";
        return clean.Length > MaxSheetNameLength ? clean[..MaxSheetNameLength].TrimEnd() : clean;
    }
}
