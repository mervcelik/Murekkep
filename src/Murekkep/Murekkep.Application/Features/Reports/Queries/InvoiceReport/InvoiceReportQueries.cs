using Core.Application.Requests;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Features.Reports.Services;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.ReadServices;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Reports.Queries.InvoiceReport;

/// <summary>Fatura Listesi (K-070): yön zorunlu, tarih aralığı, cari ve tür filtresi; toplamlar iadeler düşülmüş.</summary>
public sealed record GetInvoiceReportQuery(
    InvoiceDirection Direction,
    DateOnly From,
    DateOnly To,
    Guid? CariId = null,
    InvoiceKind? Kind = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize) : IRequest<ReportListResponse<InvoiceReportRow, InvoiceReportSummary>>
{
    internal sealed class Handler(IReportReadService reports)
        : IRequestHandler<GetInvoiceReportQuery, ReportListResponse<InvoiceReportRow, InvoiceReportSummary>>
    {
        public async Task<ReportListResponse<InvoiceReportRow, InvoiceReportSummary>> Handle(
            GetInvoiceReportQuery request, CancellationToken cancellationToken)
        {
            var (page, summary) = await reports.GetInvoicesAsync(
                new InvoiceReportFilter(request.Direction, request.From, request.To, request.CariId, request.Kind),
                request.Page, request.PageSize, cancellationToken);
            return ReportListResponse<InvoiceReportRow, InvoiceReportSummary>.From(page, summary);
        }
    }
}

public sealed record ExportInvoiceReportQuery(InvoiceDirection Direction, DateOnly From, DateOnly To, Guid? CariId = null, InvoiceKind? Kind = null)
    : IRequest<FileContent>
{
    internal sealed class Handler(IReportReadService reports, ReportService service) : IRequestHandler<ExportInvoiceReportQuery, FileContent>
    {
        public async Task<FileContent> Handle(ExportInvoiceReportQuery request, CancellationToken cancellationToken)
        {
            var (page, s) = await reports.GetInvoicesAsync(
                new InvoiceReportFilter(request.Direction, request.From, request.To, request.CariId, request.Kind),
                1, ReportService.MaxExportRows + 1, cancellationToken);
            ReportService.EnsureExportable(page.TotalCount);

            var direction = ReportLabels.Direction(request.Direction);
            var info = new List<string> { $"{direction} faturaları", $"Tarih: {ReportLabels.Range(request.From, request.To)}" };
            if (request.Kind is { } kind) info.Add($"Tür: {ReportLabels.Kind(kind)}");
            if (request.CariId is not null && page.Items.Count > 0) info.Add($"Cari: {page.Items[0].CariTitle}");
            info.Add($"{s.Count} fatura ({s.ReturnCount} iade). İade tutarları eksi yazılmıştır.");

            var sheet = new ReportSheet(
                $"Fatura Listesi — {direction}",
                info,
                [
                    new("Tarih", ReportColumnType.Date),
                    new("Fatura no", ReportColumnType.Text),
                    new("Tür", ReportColumnType.Text),
                    new("Cari", ReportColumnType.Text),
                    new("Vade", ReportColumnType.Date),
                    new("KDV hariç (TL)", ReportColumnType.Money),
                    new("KDV (TL)", ReportColumnType.Money),
                    new("KDV dahil (TL)", ReportColumnType.Money),
                    new("Tevkifat (TL)", ReportColumnType.Money),
                    new("Cari tutarı (TL)", ReportColumnType.Money),
                ],
                page.Items.Select(r => (IReadOnlyList<object?>)
                [
                    r.InvoiceDate, r.InvoiceNo, ReportLabels.Kind(r.Kind), r.CariTitle, r.DueDate,
                    r.NetTotal, r.VatTotal, r.GrandTotal, r.WithholdingAmount, r.PayableTotal,
                ]).ToList(),
                ["Toplam", null, null, null, null, s.NetTotal, s.VatTotal, s.GrandTotal, s.WithholdingTotal, s.PayableTotal]);

            var stem = $"Fatura-Listesi-{(request.Direction == InvoiceDirection.Sales ? "Satis" : "Alis")}-" +
                       $"{ReportLabels.FileDate(request.From)}_{ReportLabels.FileDate(request.To)}";
            return service.ToExcel(sheet, stem);
        }
    }
}

public sealed class GetInvoiceReportQueryValidator : AbstractValidator<GetInvoiceReportQuery>
{
    public GetInvoiceReportQueryValidator()
    {
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.Kind).IsInEnum().When(x => x.Kind is not null);
        RuleFor(x => x.To).NotBefore(x => x.From);
        ReportValidation.Paging(this, x => x.Page, x => x.PageSize);
    }
}

public sealed class ExportInvoiceReportQueryValidator : AbstractValidator<ExportInvoiceReportQuery>
{
    public ExportInvoiceReportQueryValidator()
    {
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.Kind).IsInEnum().When(x => x.Kind is not null);
        RuleFor(x => x.To).NotBefore(x => x.From);
    }
}
