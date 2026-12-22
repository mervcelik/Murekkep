using Core.Persistence.Paging;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Services.ReadServices;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Persistence.Contexts;

namespace Murekkep.Persistence.ReadServices;

/// <summary>Rapor sorguları (01-PROJE-TANIMI.md §9). İade faturası tutarları eksi işaretle toplanır.</summary>
public sealed class ReportReadService(AppDbContext context) : IReportReadService
{
    public async Task<(IPaginate<CariBalanceRow> Page, CariBalanceSummary Summary)> GetCariBalancesAsync(
        CariBalanceFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var transactions = context.CariTransactions.AsNoTracking();
        if (filter.AsOf is { } asOf) transactions = transactions.Where(t => t.Date <= asOf);

        var sums = await transactions
            .GroupBy(t => t.CariId)
            .Select(g => new
            {
                CariId = g.Key,
                Debit = g.Sum(t => t.DebitCredit == DebitCredit.Debit ? t.AmountTry : 0m),
                Credit = g.Sum(t => t.DebitCredit == DebitCredit.Credit ? t.AmountTry : 0m),
            })
            .ToDictionaryAsync(x => x.CariId, cancellationToken);

        var cariler = context.Cariler.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            cariler = cariler.Where(c => c.Title.Contains(term) || c.TaxNumber.Contains(term));
        }

        var list = await cariler
            .OrderBy(c => c.Title).ThenBy(c => c.Id)
            .Select(c => new { c.Id, c.Title, c.TaxNumber, c.IsActive })
            .ToListAsync(cancellationToken);

        var rows = list
            .Select(c =>
            {
                sums.TryGetValue(c.Id, out var s);
                var debit = s?.Debit ?? 0m;
                var credit = s?.Credit ?? 0m;
                return new CariBalanceRow(c.Id, c.Title, c.TaxNumber, c.IsActive, debit, credit, debit - credit);
            })
            .Where(r => filter.Side switch
            {
                BalanceSide.Debit => r.Balance > 0,
                BalanceSide.Credit => r.Balance < 0,
                _ => filter.IncludeZero || r.Balance != 0,
            })
            .ToList();

        var summary = new CariBalanceSummary(
            rows.Count,
            rows.Where(r => r.Balance > 0).Sum(r => r.Balance),
            rows.Where(r => r.Balance < 0).Sum(r => -r.Balance),
            rows.Sum(r => r.Balance));

        return (rows.ToPaginate(page, pageSize), summary);
    }

    public async Task<(IPaginate<InvoiceReportRow> Page, InvoiceReportSummary Summary)> GetInvoicesAsync(
        InvoiceReportFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = context.Invoices.AsNoTracking()
            .Where(i => i.Direction == filter.Direction && i.InvoiceDate >= filter.From && i.InvoiceDate <= filter.To);
        if (filter.CariId is { } cariId) query = query.Where(i => i.CariId == cariId);
        if (filter.Kind is { } kind) query = query.Where(i => i.Kind == kind);

        var totals = await query
            .GroupBy(_ => 1)
            .Select(g => new InvoiceReportSummary(
                g.Count(),
                g.Count(i => i.Kind == InvoiceKind.Return),
                g.Sum(i => i.Kind == InvoiceKind.Return ? -i.NetTotal : i.NetTotal),
                g.Sum(i => i.Kind == InvoiceKind.Return ? -i.VatTotal : i.VatTotal),
                g.Sum(i => i.Kind == InvoiceKind.Return ? -i.GrandTotal : i.GrandTotal),
                g.Sum(i => i.Kind == InvoiceKind.Return ? -i.WithholdingAmount : i.WithholdingAmount),
                g.Sum(i => i.Kind == InvoiceKind.Return ? -i.PayableTotal : i.PayableTotal)))
            .FirstOrDefaultAsync(cancellationToken);

        var rows = await query
            .OrderBy(i => i.InvoiceDate).ThenBy(i => i.InvoiceNo).ThenBy(i => i.Id)
            .Select(i => new InvoiceReportRow(
                i.Id, i.InvoiceDate, i.InvoiceNo, i.Kind, i.DueDate, i.CariId,
                i.Cari != null ? i.Cari.Title : string.Empty,
                i.Kind == InvoiceKind.Return ? -i.NetTotal : i.NetTotal,
                i.Kind == InvoiceKind.Return ? -i.VatTotal : i.VatTotal,
                i.Kind == InvoiceKind.Return ? -i.GrandTotal : i.GrandTotal,
                i.Kind == InvoiceKind.Return ? -i.WithholdingAmount : i.WithholdingAmount,
                i.Kind == InvoiceKind.Return ? -i.PayableTotal : i.PayableTotal))
            .ToPaginateAsync(page, pageSize, cancellationToken);

        return (rows, totals ?? new InvoiceReportSummary(0, 0, 0m, 0m, 0m, 0m, 0m));
    }

    public async Task<MonthlyReport> GetMonthlyAsync(int year, CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, 1, 1);
        var end = new DateOnly(year, 12, 31);
        var data = await InvoiceTotalsBy(start, end)
            .GroupBy(i => new { i.InvoiceDate.Month, i.Direction })
            .Select(g => new
            {
                g.Key.Month,
                g.Key.Direction,
                Net = g.Sum(i => i.Kind == InvoiceKind.Return ? -i.NetTotal : i.NetTotal),
                Vat = g.Sum(i => i.Kind == InvoiceKind.Return ? -i.VatTotal : i.VatTotal),
                Gross = g.Sum(i => i.Kind == InvoiceKind.Return ? -i.GrandTotal : i.GrandTotal),
            })
            .ToListAsync(cancellationToken);

        VatSplit Split(int month, InvoiceDirection direction) =>
            data.FirstOrDefault(d => d.Month == month && d.Direction == direction) is { } d
                ? new VatSplit(d.Net, d.Vat, d.Gross)
                : VatSplit.Zero;

        var months = Enumerable.Range(1, 12)
            .Select(m => new MonthlyRow(m, Split(m, InvoiceDirection.Sales), Split(m, InvoiceDirection.Purchase)))
            .ToList();

        return new MonthlyReport(year, months, Sum(months.Select(m => m.Sales)), Sum(months.Select(m => m.Purchases)));
    }

    public async Task<VatReport> GetVatAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var invoices = InvoiceTotalsBy(from, to);

        var rows = await (
                from l in context.InvoiceLines.AsNoTracking()
                join i in invoices on l.InvoiceId equals i.Id
                group new { l.NetAmount, l.VatAmount, i.Kind } by new { i.Direction, l.VatRate } into g
                select new VatReportRow(
                    g.Key.Direction,
                    g.Key.VatRate,
                    g.Sum(x => x.Kind == InvoiceKind.Return ? -x.NetAmount : x.NetAmount),
                    g.Sum(x => x.Kind == InvoiceKind.Return ? -x.VatAmount : x.VatAmount)))
            .ToListAsync(cancellationToken);

        var withholding = await invoices
            .GroupBy(i => i.Direction)
            .Select(g => new
            {
                Direction = g.Key,
                Amount = g.Sum(i => i.Kind == InvoiceKind.Return ? -i.WithholdingAmount : i.WithholdingAmount),
            })
            .ToListAsync(cancellationToken);

        var ordered = rows.OrderBy(r => r.Direction).ThenByDescending(r => r.VatRate).ToList();
        var totals = new[] { InvoiceDirection.Sales, InvoiceDirection.Purchase }
            .Select(d => new VatDirectionTotal(
                d,
                ordered.Where(r => r.Direction == d).Sum(r => r.Net),
                ordered.Where(r => r.Direction == d).Sum(r => r.Vat),
                withholding.FirstOrDefault(w => w.Direction == d)?.Amount ?? 0m))
            .ToList();

        return new VatReport(from, to, ordered, totals);
    }

    public async Task<(IPaginate<DueReportRow> Page, DueReportSummary Summary)> GetDueAsync(
        DueReportFilter filter, DateOnly today, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var types = DueTypes(filter.Side, filter.Kind);
        var query = context.CariTransactions.AsNoTracking()
            .Where(t => t.DueDate != null && t.DueDate >= filter.From && t.DueDate <= filter.To && types.Contains(t.Type));
        if (filter.CariId is { } cariId) query = query.Where(t => t.CariId == cariId);

        var totals = await query
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Count = g.Count(),
                Receivable = g.Sum(t =>
                    t.Type == TransactionType.SalesInvoice || t.Type == TransactionType.ReceivedCheque || t.Type == TransactionType.ReceivedNote
                        ? t.AmountTry
                        : 0m),
                Payable = g.Sum(t =>
                    t.Type == TransactionType.PurchaseInvoice || t.Type == TransactionType.IssuedCheque || t.Type == TransactionType.IssuedNote
                        ? t.AmountTry
                        : 0m),
                OverdueCount = g.Count(t => t.DueDate < today),
                OverdueTotal = g.Sum(t => t.DueDate < today ? t.AmountTry : 0m),
            })
            .FirstOrDefaultAsync(cancellationToken);

        var raw = await (
                from t in query
                join c in context.Cariler.AsNoTracking() on t.CariId equals c.Id
                orderby t.DueDate, t.Date, t.Id
                select new
                {
                    t.Id, t.Type, t.SourceType, t.SourceId, DueDate = t.DueDate!.Value, t.Date,
                    DocumentNo = t.DocumentNo ?? (t.Instrument != null ? t.Instrument.Number : null),
                    t.CariId, c.Title, t.AmountTry,
                })
            .ToPaginateAsync(page, pageSize, cancellationToken);

        var rows = new Paginate<DueReportRow>(
            raw.Items.Select(x => new DueReportRow(
                x.Id, x.Type, x.SourceType, x.SourceId, x.DueDate, x.Date, x.DocumentNo, x.CariId, x.Title, x.AmountTry,
                SideOf(x.Type), x.DueDate.DayNumber - today.DayNumber)).ToList(),
            raw.Page, raw.PageSize, raw.TotalCount);

        var summary = totals is null
            ? new DueReportSummary(0, 0m, 0m, 0, 0m)
            : new DueReportSummary(totals.Count, totals.Receivable, totals.Payable, totals.OverdueCount, totals.OverdueTotal);
        return (rows, summary);
    }

    public async Task<(IPaginate<UnitPriceRow> Page, UnitPriceSummary Summary)> SearchUnitPricesAsync(
        UnitPriceFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var term = InvoiceLine.NormalizeSearchText(filter.Query);
        var invoices = context.Invoices.AsNoTracking();
        if (filter.Direction is { } direction) invoices = invoices.Where(i => i.Direction == direction);
        if (filter.From is { } from) invoices = invoices.Where(i => i.InvoiceDate >= from);
        if (filter.To is { } to) invoices = invoices.Where(i => i.InvoiceDate <= to);
        if (filter.CariId is { } cariId) invoices = invoices.Where(i => i.CariId == cariId);

        var matches =
            from l in context.InvoiceLines.AsNoTracking()
            join i in invoices on l.InvoiceId equals i.Id
            where l.SearchText.Contains(term)
            select new { Line = l, Invoice = i };

        var normal = matches.Where(m => m.Invoice.Kind == InvoiceKind.Normal);
        var stats = await normal
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Min = g.Min(m => m.Line.UnitPrice),
                Max = g.Max(m => m.Line.UnitPrice),
                Avg = g.Average(m => m.Line.UnitPrice),
                Quantity = g.Sum(m => m.Line.Quantity),
            })
            .FirstOrDefaultAsync(cancellationToken);
        var last = await normal
            .OrderByDescending(m => m.Invoice.InvoiceDate).ThenByDescending(m => m.Invoice.CreatedAt).ThenByDescending(m => m.Line.LineNo)
            .Select(m => new { m.Line.UnitPrice, m.Invoice.InvoiceDate })
            .FirstOrDefaultAsync(cancellationToken);

        var rows = await matches
            .OrderByDescending(m => m.Invoice.InvoiceDate).ThenByDescending(m => m.Invoice.CreatedAt).ThenBy(m => m.Line.LineNo)
            .Select(m => new UnitPriceRow(
                m.Line.Id, m.Invoice.Id, m.Invoice.InvoiceDate, m.Invoice.InvoiceNo, m.Invoice.Direction, m.Invoice.Kind,
                m.Invoice.CariId, m.Invoice.Cari != null ? m.Invoice.Cari.Title : string.Empty,
                m.Line.Description, m.Line.Quantity, m.Line.UnitName, m.Line.UnitPrice, m.Line.DiscountType,
                m.Line.DiscountValue, m.Line.VatRate))
            .ToPaginateAsync(page, pageSize, cancellationToken);

        var summary = new UnitPriceSummary(
            rows.TotalCount,
            stats?.Min,
            stats?.Max,
            stats is null ? null : decimal.Round(stats.Avg, 4, MidpointRounding.AwayFromZero),
            last?.UnitPrice,
            last?.InvoiceDate,
            stats?.Quantity ?? 0m);
        return (rows, summary);
    }

    private IQueryable<Invoice> InvoiceTotalsBy(DateOnly from, DateOnly to) =>
        context.Invoices.AsNoTracking().Where(i => i.InvoiceDate >= from && i.InvoiceDate <= to);

    private static VatSplit Sum(IEnumerable<VatSplit> items)
    {
        var list = items.ToList();
        return new VatSplit(list.Sum(x => x.Net), list.Sum(x => x.Vat), list.Sum(x => x.Gross));
    }

    internal static DueSide SideOf(TransactionType type) => type switch
    {
        TransactionType.SalesInvoice or TransactionType.ReceivedCheque or TransactionType.ReceivedNote => DueSide.Receivable,
        _ => DueSide.Payable,
    };

    internal static TransactionType[] DueTypes(DueSide side, DueKind kind)
    {
        (TransactionType Type, DueSide Side, DueKind Kind)[] all =
        [
            (TransactionType.SalesInvoice, DueSide.Receivable, DueKind.Invoice),
            (TransactionType.PurchaseInvoice, DueSide.Payable, DueKind.Invoice),
            (TransactionType.ReceivedCheque, DueSide.Receivable, DueKind.Cheque),
            (TransactionType.IssuedCheque, DueSide.Payable, DueKind.Cheque),
            (TransactionType.ReceivedNote, DueSide.Receivable, DueKind.Note),
            (TransactionType.IssuedNote, DueSide.Payable, DueKind.Note),
        ];
        return all
            .Where(x => (side == DueSide.All || x.Side == side) && (kind == DueKind.All || x.Kind == kind))
            .Select(x => x.Type)
            .ToArray();
    }
}
