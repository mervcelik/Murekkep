using Core.Persistence.Paging;
using Murekkep.Application.Features.Reports.Models;

namespace Murekkep.Application.Services.ReadServices;

/// <summary>Rapor sorguları (Persistence); salt okunur, projeksiyonla. Kiracı ve silinmiş kayıt filtreleri uygulanır.</summary>
public interface IReportReadService
{
    Task<(IPaginate<CariBalanceRow> Page, CariBalanceSummary Summary)> GetCariBalancesAsync(
        CariBalanceFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<(IPaginate<InvoiceReportRow> Page, InvoiceReportSummary Summary)> GetInvoicesAsync(
        InvoiceReportFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<MonthlyReport> GetMonthlyAsync(int year, CancellationToken cancellationToken = default);

    Task<VatReport> GetVatAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    Task<(IPaginate<DueReportRow> Page, DueReportSummary Summary)> GetDueAsync(
        DueReportFilter filter, DateOnly today, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<(IPaginate<UnitPriceRow> Page, UnitPriceSummary Summary)> SearchUnitPricesAsync(
        UnitPriceFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);
}
