using Core.Application.Requests;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Features.Reports.Services;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.ReadServices;

namespace Murekkep.Application.Features.Reports.Queries.DueReport;

/// <summary>
/// Vade Raporu (K-070): vadesi aralıkta olan fatura, çek ve senetler, vade sırasıyla. "Ödendi" bilgisi tutulmaz
/// (tahsilat/ödeme faturaya eşlenmez); rapor vade takvimidir.
/// </summary>
public sealed record GetDueReportQuery(
    DateOnly From,
    DateOnly To,
    DueSide Side = DueSide.All,
    DueKind Kind = DueKind.All,
    Guid? CariId = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize) : IRequest<ReportListResponse<DueReportRow, DueReportSummary>>
{
    internal sealed class Handler(IReportReadService reports, ReportService service)
        : IRequestHandler<GetDueReportQuery, ReportListResponse<DueReportRow, DueReportSummary>>
    {
        public async Task<ReportListResponse<DueReportRow, DueReportSummary>> Handle(GetDueReportQuery request, CancellationToken cancellationToken)
        {
            var (page, summary) = await reports.GetDueAsync(
                new DueReportFilter(request.From, request.To, request.Side, request.Kind, request.CariId),
                service.Today, request.Page, request.PageSize, cancellationToken);
            return ReportListResponse<DueReportRow, DueReportSummary>.From(page, summary);
        }
    }
}

public sealed record ExportDueReportQuery(DateOnly From, DateOnly To, DueSide Side = DueSide.All, DueKind Kind = DueKind.All, Guid? CariId = null)
    : IRequest<FileContent>
{
    internal sealed class Handler(IReportReadService reports, ReportService service) : IRequestHandler<ExportDueReportQuery, FileContent>
    {
        public async Task<FileContent> Handle(ExportDueReportQuery request, CancellationToken cancellationToken)
        {
            var (page, s) = await reports.GetDueAsync(
                new DueReportFilter(request.From, request.To, request.Side, request.Kind, request.CariId),
                service.Today, 1, ReportService.MaxExportRows + 1, cancellationToken);
            ReportService.EnsureExportable(page.TotalCount);

            var info = new List<string>
            {
                $"Vade: {ReportLabels.Range(request.From, request.To)} · Rapor tarihi: {ReportLabels.Date(service.Today)}",
                "Kapsam: " + request.Side switch
                {
                    DueSide.Receivable => "Alacaklar (satış faturası, alınan çek/senet)",
                    DueSide.Payable => "Borçlar (alış faturası, verilen çek/senet)",
                    _ => "Alacaklar ve borçlar",
                } + request.Kind switch
                {
                    DueKind.Invoice => " · sadece faturalar",
                    DueKind.Cheque => " · sadece çekler",
                    DueKind.Note => " · sadece senetler",
                    _ => "",
                },
                $"Alacak: {ReportLabels.Money(s.ReceivableTotal)} · Borç: {ReportLabels.Money(s.PayableTotal)} · " +
                $"Vadesi geçmiş: {s.OverdueCount} kayıt, {ReportLabels.Money(s.OverdueTotal)}",
                "Gün: vadeye kalan gün; eksi değer vadesinin geçtiğini gösterir. Ödeme eşleştirmesi tutulmaz.",
            };

            var sheet = new ReportSheet(
                "Vade Raporu",
                info,
                [
                    new("Vade", ReportColumnType.Date),
                    new("Gün", ReportColumnType.Integer),
                    new("Tür", ReportColumnType.Text),
                    new("Belge no", ReportColumnType.Text),
                    new("Cari", ReportColumnType.Text),
                    new("Belge tarihi", ReportColumnType.Date),
                    new("Alacak/Borç", ReportColumnType.Text),
                    new("Tutar (TL)", ReportColumnType.Money),
                ],
                page.Items.Select(r => (IReadOnlyList<object?>)
                [
                    r.DueDate, r.DaysLeft, TransactionTypeLabels.Of(r.Type), r.DocumentNo, r.CariTitle, r.Date,
                    ReportLabels.Side(r.Side), r.Amount,
                ]).ToList());

            return service.ToExcel(sheet, $"Vade-Raporu-{ReportLabels.FileDate(request.From)}_{ReportLabels.FileDate(request.To)}");
        }
    }
}

public sealed class GetDueReportQueryValidator : AbstractValidator<GetDueReportQuery>
{
    public GetDueReportQueryValidator()
    {
        RuleFor(x => x.Side).IsInEnum();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.To).NotBefore(x => x.From);
        ReportValidation.Paging(this, x => x.Page, x => x.PageSize);
    }
}

public sealed class ExportDueReportQueryValidator : AbstractValidator<ExportDueReportQuery>
{
    public ExportDueReportQueryValidator()
    {
        RuleFor(x => x.Side).IsInEnum();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.To).NotBefore(x => x.From);
    }
}
