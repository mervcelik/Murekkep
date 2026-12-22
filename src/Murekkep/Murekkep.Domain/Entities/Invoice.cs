using Core.Domain.Entities;
using Murekkep.Domain.Common;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Invoices;
using Murekkep.Domain.ValueObjects;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Alış/satış faturası (01-PROJE-TANIMI.md §6). Resmi fatura burada kesilmez; kayıt altına alınır.
/// Toplamlar <see cref="InvoiceCalculator"/> ile sunucuda hesaplanır (<see cref="Recalculate"/>).
/// </summary>
public class Invoice : Entity<Guid>, ITenantEntity
{
    public const int InvoiceNoMaxLength = 50;

    public Guid CompanyId { get; set; }
    public Guid CariId { get; set; }
    public Cari? Cari { get; set; }

    public InvoiceDirection Direction { get; set; }
    public InvoiceKind Kind { get; set; }
    public InvoiceSource Source { get; set; } = InvoiceSource.Manual;

    /// <summary>Her zaman elle (XML'de XML'den) girilir (K-061).</summary>
    public string InvoiceNo { get; set; } = string.Empty;

    /// <summary>e-Arşiv/e-Fatura evrensel kimliği (opsiyonel).</summary>
    public Guid? Ettn { get; set; }

    public DateOnly InvoiceDate { get; set; }
    public DateOnly? DueDate { get; set; }

    /// <summary>Tevkifat oranı, onda bir cinsinden (5 = 5/10). Null: tevkifat yok (K-058).</summary>
    public int? WithholdingTenths { get; set; }

    public decimal GrossTotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal NetTotal { get; set; }
    public decimal VatTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal WithholdingAmount { get; set; }

    /// <summary>Cari hesaba yansıyan tutar = genel toplam − tevkifat.</summary>
    public decimal PayableTotal { get; set; }

    public string Currency { get; set; } = Money.Try;
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal PayableTotalTry { get; set; }

    /// <summary>Faturaya yüklenen resmi PDF (kalıcı; K-024, K-021).</summary>
    public Guid? OfficialPdfFileId { get; set; }
    public StoredFile? OfficialPdfFile { get; set; }

    public List<InvoiceLine> Lines { get; set; } = [];
    public List<InvoiceNote> Notes { get; set; } = [];

    public DebitCredit DebitCredit => InvoiceRules.DebitCreditOf(Direction, Kind);

    /// <summary>Kalem ve fatura toplamlarını yeniden hesaplar.</summary>
    public InvoiceTotals Recalculate()
    {
        var ordered = Lines.OrderBy(l => l.LineNo).ToList();
        var totals = InvoiceCalculator.Calculate(
            ordered.Select(l => new InvoiceLineInput(l.Quantity, l.UnitPrice, l.DiscountType, l.DiscountValue, l.VatRate)).ToList(),
            WithholdingTenths);

        for (var i = 0; i < ordered.Count; i++)
        {
            var line = ordered[i];
            var result = totals.Lines[i];
            line.GrossAmount = result.GrossAmount;
            line.DiscountAmount = result.DiscountAmount;
            line.NetAmount = result.NetAmount;
            line.VatAmount = result.VatAmount;
            line.LineTotal = result.LineTotal;
        }

        GrossTotal = totals.GrossTotal;
        DiscountTotal = totals.DiscountTotal;
        NetTotal = totals.NetTotal;
        VatTotal = totals.VatTotal;
        GrandTotal = totals.GrandTotal;
        WithholdingAmount = totals.WithholdingAmount;
        PayableTotal = totals.PayableTotal;
        PayableTotalTry = Money.RoundAmount(PayableTotal * ExchangeRate);
        return totals;
    }
}
