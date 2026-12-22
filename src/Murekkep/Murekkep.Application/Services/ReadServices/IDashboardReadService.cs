using Murekkep.Application.Features.Dashboard.Models;
using Murekkep.Application.Features.Reports.Models;

namespace Murekkep.Application.Services.ReadServices;

/// <summary>Ana ekran rakamları (Persistence); salt okunur. Kiracı filtresi uygulanır.</summary>
public interface IDashboardReadService
{
    /// <summary>Tüm carilerin bakiyelerinden: borçlu bakiyeler toplamı ve alacaklı bakiyeler toplamı (pozitif).</summary>
    Task<(decimal Receivable, decimal Payable)> GetBalanceTotalsAsync(CancellationToken cancellationToken = default);

    /// <summary>Tarih aralığındaki satış ve alış faturaları; iadeler düşülmüş.</summary>
    Task<(VatSplit Sales, VatSplit Purchases)> GetInvoiceTotalsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DashboardInvoiceDto>> GetLastInvoicesAsync(int count, CancellationToken cancellationToken = default);
}
