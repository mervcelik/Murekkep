using Core.CrossCuttingConcerns.Exceptions;
using Murekkep.Application.Common;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.Abstractions;

namespace Murekkep.Application.Features.Reports.Services;

/// <summary>Raporların ortak yardımcıları: bugünün tarihi, yıl sınırları, Excel dosyası üretimi (K-071).</summary>
public sealed class ReportService(IExcelReportWriter writer, TimeProvider timeProvider)
{
    /// <summary>Excel'e aktarılabilecek en fazla satır; aşılırsa filtre daraltılması istenir.</summary>
    public const int MaxExportRows = 50_000;

    public const int MinYear = 2000;

    public DateOnly Today => BusinessCalendar.Today(timeProvider);

    public int MaxYear => Today.Year + 1;

    public FileContent ToExcel(ReportSheet sheet, string fileStem) =>
        new(new MemoryStream(writer.Write(sheet)), fileStem + ".xlsx", IExcelReportWriter.ContentType);

    /// <summary>Excel için tüm satırlar tek sayfada alınır; sınır aşılırsa 400 <c>REPORT_TOO_LARGE</c>.</summary>
    public static void EnsureExportable(int totalCount)
    {
        if (totalCount > MaxExportRows)
            throw new BusinessException(ReportErrors.TooLarge,
                $"Rapor Excel'e aktarmak için çok büyük ({totalCount:N0} satır, en fazla {MaxExportRows:N0}). Filtreleri daraltın.");
    }
}
