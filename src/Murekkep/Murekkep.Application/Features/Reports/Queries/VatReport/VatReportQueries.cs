using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Features.Reports.Services;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.ReadServices;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Reports.Queries.VatReport;

/// <summary>KDV Özeti (K-070): orana göre matrah ve KDV, alış/satış ayrı; iadeler düşülmüş, tevkifat yön toplamında.</summary>
public sealed record GetVatReportQuery(DateOnly From, DateOnly To) : IRequest<Models.VatReport>
{
    internal sealed class Handler(IReportReadService reports) : IRequestHandler<GetVatReportQuery, Models.VatReport>
    {
        public Task<Models.VatReport> Handle(GetVatReportQuery request, CancellationToken cancellationToken) =>
            reports.GetVatAsync(request.From, request.To, cancellationToken);
    }
}

public sealed record ExportVatReportQuery(DateOnly From, DateOnly To) : IRequest<FileContent>
{
    internal sealed class Handler(IReportReadService reports, ReportService service) : IRequestHandler<ExportVatReportQuery, FileContent>
    {
        public async Task<FileContent> Handle(ExportVatReportQuery request, CancellationToken cancellationToken)
        {
            var report = await reports.GetVatAsync(request.From, request.To, cancellationToken);
            var rows = new List<IReadOnlyList<object?>>();
            foreach (var total in report.Totals)
            {
                var label = ReportLabels.Direction(total.Direction);
                rows.AddRange(report.Rows.Where(r => r.Direction == total.Direction)
                    .Select(r => (IReadOnlyList<object?>)[label, r.VatRate, r.Net, r.Vat, null]));
                rows.Add([$"{label} toplamı", null, total.Net, total.Vat, total.Withholding]);
            }

            var sheet = new ReportSheet(
                "KDV Özeti",
                [$"Tarih: {ReportLabels.Range(request.From, request.To)}", "İade faturaları düşülmüştür. Tevkifat fatura bazındadır."],
                [
                    new("Yön", ReportColumnType.Text),
                    new("KDV oranı", ReportColumnType.Percent),
                    new("Matrah (TL)", ReportColumnType.Money),
                    new("KDV (TL)", ReportColumnType.Money),
                    new("Tevkifat (TL)", ReportColumnType.Money),
                ],
                rows);
            return service.ToExcel(sheet, $"KDV-Ozeti-{ReportLabels.FileDate(request.From)}_{ReportLabels.FileDate(request.To)}");
        }
    }
}

public sealed class GetVatReportQueryValidator : AbstractValidator<GetVatReportQuery>
{
    public GetVatReportQueryValidator() => RuleFor(x => x.To).NotBefore(x => x.From);
}

public sealed class ExportVatReportQueryValidator : AbstractValidator<ExportVatReportQuery>
{
    public ExportVatReportQueryValidator() => RuleFor(x => x.To).NotBefore(x => x.From);
}
