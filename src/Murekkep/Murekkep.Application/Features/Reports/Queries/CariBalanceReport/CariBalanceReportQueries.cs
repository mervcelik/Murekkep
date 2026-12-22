using Core.Application.Requests;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Features.Reports.Services;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.ReadServices;

namespace Murekkep.Application.Features.Reports.Queries.CariBalanceReport;

/// <summary>Cari Bakiye Listesi (K-070): tarih itibarıyla borçlu/alacaklı cariler, ünvan sırasıyla.</summary>
public sealed record GetCariBalanceReportQuery(
    DateOnly? AsOf,
    BalanceSide Side = BalanceSide.All,
    bool IncludeZero = false,
    string? Search = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize) : IRequest<ReportListResponse<CariBalanceRow, CariBalanceSummary>>
{
    internal sealed class Handler(IReportReadService reports)
        : IRequestHandler<GetCariBalanceReportQuery, ReportListResponse<CariBalanceRow, CariBalanceSummary>>
    {
        public async Task<ReportListResponse<CariBalanceRow, CariBalanceSummary>> Handle(
            GetCariBalanceReportQuery request, CancellationToken cancellationToken)
        {
            var (page, summary) = await reports.GetCariBalancesAsync(
                new CariBalanceFilter(request.AsOf, request.Side, request.IncludeZero, request.Search),
                request.Page, request.PageSize, cancellationToken);
            return ReportListResponse<CariBalanceRow, CariBalanceSummary>.From(page, summary);
        }
    }
}

/// <summary>Cari Bakiye Listesi, Excel (.xlsx).</summary>
public sealed record ExportCariBalanceReportQuery(DateOnly? AsOf, BalanceSide Side = BalanceSide.All, bool IncludeZero = false, string? Search = null)
    : IRequest<FileContent>
{
    internal sealed class Handler(IReportReadService reports, ReportService service) : IRequestHandler<ExportCariBalanceReportQuery, FileContent>
    {
        public async Task<FileContent> Handle(ExportCariBalanceReportQuery request, CancellationToken cancellationToken)
        {
            var (page, summary) = await reports.GetCariBalancesAsync(
                new CariBalanceFilter(request.AsOf, request.Side, request.IncludeZero, request.Search),
                1, ReportService.MaxExportRows + 1, cancellationToken);
            ReportService.EnsureExportable(page.TotalCount);

            var info = new List<string>
            {
                request.AsOf is { } asOf ? $"Tarih itibarıyla: {ReportLabels.Date(asOf)}" : "Tüm hareketler",
                "Bakiye: " + request.Side switch
                {
                    BalanceSide.Debit => "Borçlu cariler",
                    BalanceSide.Credit => "Alacaklı cariler",
                    _ => request.IncludeZero ? "Tümü (sıfır bakiyeler dahil)" : "Tümü",
                },
            };
            if (!string.IsNullOrWhiteSpace(request.Search)) info.Add($"Arama: {request.Search.Trim()}");
            info.Add($"Toplam alacak: {ReportLabels.Money(summary.TotalReceivable)} · Toplam borç: {ReportLabels.Money(summary.TotalPayable)}");

            var sheet = new ReportSheet(
                "Cari Bakiye Listesi",
                info,
                [
                    new("Ünvan", ReportColumnType.Text),
                    new("Vergi No / TCKN", ReportColumnType.Text),
                    new("Durum", ReportColumnType.Text),
                    new("Borç (TL)", ReportColumnType.Money),
                    new("Alacak (TL)", ReportColumnType.Money),
                    new("Bakiye (TL)", ReportColumnType.Money),
                    new("B/A", ReportColumnType.Text),
                ],
                page.Items.Select(r => (IReadOnlyList<object?>)
                [
                    r.Title, r.TaxNumber, r.IsActive ? "Aktif" : "Pasif", r.TotalDebit, r.TotalCredit, Math.Abs(r.Balance),
                    r.Balance > 0 ? "B" : r.Balance < 0 ? "A" : "",
                ]).ToList(),
                ["Toplam", null, null, page.Items.Sum(r => r.TotalDebit), page.Items.Sum(r => r.TotalCredit),
                    Math.Abs(summary.NetBalance), summary.NetBalance > 0 ? "B" : summary.NetBalance < 0 ? "A" : ""]);

            var stem = "Cari-Bakiye-Listesi-" + ReportLabels.FileDate(request.AsOf ?? service.Today);
            return service.ToExcel(sheet, stem);
        }
    }
}

public sealed class GetCariBalanceReportQueryValidator : AbstractValidator<GetCariBalanceReportQuery>
{
    public GetCariBalanceReportQueryValidator()
    {
        RuleFor(x => x.Side).IsInEnum();
        RuleFor(x => x.Search).MaximumLength(100);
        ReportValidation.Paging(this, x => x.Page, x => x.PageSize);
    }
}

public sealed class ExportCariBalanceReportQueryValidator : AbstractValidator<ExportCariBalanceReportQuery>
{
    public ExportCariBalanceReportQueryValidator()
    {
        RuleFor(x => x.Side).IsInEnum();
        RuleFor(x => x.Search).MaximumLength(100);
    }
}
