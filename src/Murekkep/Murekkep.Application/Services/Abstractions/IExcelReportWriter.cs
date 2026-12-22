using Murekkep.Application.Features.Reports.Models;

namespace Murekkep.Application.Services.Abstractions;

/// <summary>Raporu .xlsx olarak yazar (Infrastructure, ClosedXML; K-071).</summary>
public interface IExcelReportWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    byte[] Write(ReportSheet sheet);
}
