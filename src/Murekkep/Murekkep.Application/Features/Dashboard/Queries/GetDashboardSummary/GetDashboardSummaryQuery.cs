using MediatR;
using Murekkep.Application.Features.CarryOvers.Queries.GetCarryOverStatus;
using Murekkep.Application.Features.Dashboard.Models;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Features.Reports.Services;
using Murekkep.Application.Services.ReadServices;

namespace Murekkep.Application.Features.Dashboard.Queries.GetDashboardSummary;

/// <summary>
/// Ana ekran özeti, tek istekte (K-040): toplam alacak/borç, bu ay satış/alış (K-041), 7 gün içinde vadesi gelenler
/// (bugün dahil), son 30 günde vadesi geçenler (K-073), son 5 fatura ve devir durumu (K-037).
/// </summary>
public sealed record GetDashboardSummaryQuery : IRequest<DashboardSummaryDto>
{
    internal sealed class Handler(IDashboardReadService dashboard, IReportReadService reports, ReportService service, ISender sender)
        : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
    {
        public async Task<DashboardSummaryDto> Handle(GetDashboardSummaryQuery request, CancellationToken cancellationToken)
        {
            var today = service.Today;
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var (receivable, payable) = await dashboard.GetBalanceTotalsAsync(cancellationToken);
            var (sales, purchases) = await dashboard.GetInvoiceTotalsAsync(monthStart, monthEnd, cancellationToken);
            var upcoming = await DueList(today, today.AddDays(DashboardLimits.UpcomingDays), today, cancellationToken);
            var overdue = await DueList(today.AddDays(-DashboardLimits.OverdueDays), today.AddDays(-1), today, cancellationToken);
            var last = await dashboard.GetLastInvoicesAsync(DashboardLimits.LastInvoices, cancellationToken);
            var carryOver = await sender.Send(new GetCarryOverStatusQuery(today.Year), cancellationToken);

            return new DashboardSummaryDto(today, receivable, payable, monthStart, monthEnd, sales, purchases, upcoming, overdue, last, carryOver);
        }

        private async Task<DashboardDueList> DueList(DateOnly from, DateOnly to, DateOnly today, CancellationToken cancellationToken)
        {
            var (page, summary) = await reports.GetDueAsync(
                new DueReportFilter(from, to, DueSide.All, DueKind.All, null), today, 1, DashboardLimits.DueItems, cancellationToken);
            return new DashboardDueList(from, to, summary.Count, summary.ReceivableTotal, summary.PayableTotal, page.Items);
        }
    }
}
