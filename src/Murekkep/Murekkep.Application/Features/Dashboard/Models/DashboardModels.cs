using Murekkep.Application.Features.CarryOvers.Models;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Dashboard.Models;

/// <summary>Ana ekran özeti (01-PROJE-TANIMI.md §3.2, K-040, K-041, K-073); tek istekte.</summary>
public sealed record DashboardSummaryDto(
    DateOnly Today,
    decimal TotalReceivable,
    decimal TotalPayable,
    DateOnly MonthStart,
    DateOnly MonthEnd,
    VatSplit MonthSales,
    VatSplit MonthPurchases,
    DashboardDueList Upcoming,
    DashboardDueList Overdue,
    IReadOnlyList<DashboardInvoiceDto> LastInvoices,
    CarryOverStatusDto CarryOver);

/// <summary>Vade listesi: ilk <c>DashboardReadLimits.DueItems</c> kayıt + toplam adet ve tutar.</summary>
public sealed record DashboardDueList(DateOnly From, DateOnly To, int Count, decimal ReceivableTotal, decimal PayableTotal, IReadOnlyList<DueReportRow> Items);

public sealed record DashboardInvoiceDto(
    Guid Id, InvoiceDirection Direction, InvoiceKind Kind, string InvoiceNo, DateOnly InvoiceDate, string CariTitle, decimal GrandTotal);

public static class DashboardLimits
{
    public const int UpcomingDays = 7;
    /// <summary>K-073: geçmiş vadeliler son 30 gün.</summary>
    public const int OverdueDays = 30;
    public const int DueItems = 10;
    public const int LastInvoices = 5;
}
