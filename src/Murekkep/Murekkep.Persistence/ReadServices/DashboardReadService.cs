using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Dashboard.Models;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Services.ReadServices;
using Murekkep.Domain.Enums;
using Murekkep.Persistence.Contexts;

namespace Murekkep.Persistence.ReadServices;

/// <summary>Ana ekran rakamları (K-040, K-041).</summary>
public sealed class DashboardReadService(AppDbContext context) : IDashboardReadService
{
    public async Task<(decimal Receivable, decimal Payable)> GetBalanceTotalsAsync(CancellationToken cancellationToken = default)
    {
        var balances = context.CariTransactions.AsNoTracking()
            .GroupBy(t => t.CariId)
            .Select(g => g.Sum(t => t.DebitCredit == DebitCredit.Debit ? t.AmountTry : -t.AmountTry));

        var receivable = await balances.Where(b => b > 0).SumAsync(cancellationToken);
        var payable = await balances.Where(b => b < 0).SumAsync(cancellationToken);
        return (receivable, -payable);
    }

    public async Task<(VatSplit Sales, VatSplit Purchases)> GetInvoiceTotalsAsync(
        DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var data = await context.Invoices.AsNoTracking()
            .Where(i => i.InvoiceDate >= from && i.InvoiceDate <= to)
            .GroupBy(i => i.Direction)
            .Select(g => new
            {
                Direction = g.Key,
                Net = g.Sum(i => i.Kind == InvoiceKind.Return ? -i.NetTotal : i.NetTotal),
                Vat = g.Sum(i => i.Kind == InvoiceKind.Return ? -i.VatTotal : i.VatTotal),
                Gross = g.Sum(i => i.Kind == InvoiceKind.Return ? -i.GrandTotal : i.GrandTotal),
            })
            .ToListAsync(cancellationToken);

        VatSplit Of(InvoiceDirection direction) =>
            data.FirstOrDefault(d => d.Direction == direction) is { } d ? new VatSplit(d.Net, d.Vat, d.Gross) : VatSplit.Zero;

        return (Of(InvoiceDirection.Sales), Of(InvoiceDirection.Purchase));
    }

    public async Task<IReadOnlyList<DashboardInvoiceDto>> GetLastInvoicesAsync(int count, CancellationToken cancellationToken = default) =>
        await context.Invoices.AsNoTracking()
            .OrderByDescending(i => i.InvoiceDate).ThenByDescending(i => i.CreatedAt).ThenBy(i => i.Id)
            .Take(count)
            .Select(i => new DashboardInvoiceDto(
                i.Id, i.Direction, i.Kind, i.InvoiceNo, i.InvoiceDate,
                i.Cari != null ? i.Cari.Title : string.Empty, i.GrandTotal))
            .ToListAsync(cancellationToken);
}
