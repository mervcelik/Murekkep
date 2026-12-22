using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Features.Reports.Services;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.ReadServices;

namespace Murekkep.Application.Features.Reports.Queries.MonthlyReport;

/// <summary>Aylık Alış/Satış Özeti (K-070): 12 ay, KDV hariç/KDV/KDV dahil, iadeler düşülmüş.</summary>
public sealed record GetMonthlyReportQuery(int Year) : IRequest<Models.MonthlyReport>
{
    internal sealed class Handler(IReportReadService reports) : IRequestHandler<GetMonthlyReportQuery, Models.MonthlyReport>
    {
        public Task<Models.MonthlyReport> Handle(GetMonthlyReportQuery request, CancellationToken cancellationToken) =>
            reports.GetMonthlyAsync(request.Year, cancellationToken);
    }
}

public sealed record ExportMonthlyReportQuery(int Year) : IRequest<FileContent>
{
    internal sealed class Handler(IReportReadService reports, ReportService service) : IRequestHandler<ExportMonthlyReportQuery, FileContent>
    {
        public async Task<FileContent> Handle(ExportMonthlyReportQuery request, CancellationToken cancellationToken)
        {
            var report = await reports.GetMonthlyAsync(request.Year, cancellationToken);
            var sheet = new ReportSheet(
                $"Aylık Alış/Satış Özeti — {request.Year}",
                ["İade faturaları düşülmüştür."],
                [
                    new("Ay", ReportColumnType.Text),
                    new("Satış KDV hariç (TL)", ReportColumnType.Money),
                    new("Satış KDV (TL)", ReportColumnType.Money),
                    new("Satış KDV dahil (TL)", ReportColumnType.Money),
                    new("Alış KDV hariç (TL)", ReportColumnType.Money),
                    new("Alış KDV (TL)", ReportColumnType.Money),
                    new("Alış KDV dahil (TL)", ReportColumnType.Money),
                ],
                report.Months.Select(m => (IReadOnlyList<object?>)
                [
                    ReportLabels.Month(m.Month), m.Sales.Net, m.Sales.Vat, m.Sales.Gross,
                    m.Purchases.Net, m.Purchases.Vat, m.Purchases.Gross,
                ]).ToList(),
                ["Toplam", report.SalesTotal.Net, report.SalesTotal.Vat, report.SalesTotal.Gross,
                    report.PurchasesTotal.Net, report.PurchasesTotal.Vat, report.PurchasesTotal.Gross]);
            return service.ToExcel(sheet, $"Aylik-Alis-Satis-Ozeti-{request.Year}");
        }
    }
}

public sealed class GetMonthlyReportQueryValidator : AbstractValidator<GetMonthlyReportQuery>
{
    public GetMonthlyReportQueryValidator(ReportService service) =>
        RuleFor(x => x.Year).InclusiveBetween(ReportService.MinYear, service.MaxYear)
            .WithMessage($"Yıl {ReportService.MinYear} ile {service.MaxYear} arasında olmalı.");
}

public sealed class ExportMonthlyReportQueryValidator : AbstractValidator<ExportMonthlyReportQuery>
{
    public ExportMonthlyReportQueryValidator(ReportService service) =>
        RuleFor(x => x.Year).InclusiveBetween(ReportService.MinYear, service.MaxYear)
            .WithMessage($"Yıl {ReportService.MinYear} ile {service.MaxYear} arasında olmalı.");
}
