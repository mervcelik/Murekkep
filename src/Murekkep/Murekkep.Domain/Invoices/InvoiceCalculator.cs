using Murekkep.Domain.Enums;
using Murekkep.Domain.ValueObjects;

namespace Murekkep.Domain.Invoices;

public sealed record InvoiceLineInput(decimal Quantity, decimal UnitPrice, DiscountType DiscountType, decimal DiscountValue, int VatRate);

public sealed record InvoiceLineResult(decimal GrossAmount, decimal DiscountAmount, decimal NetAmount, decimal VatAmount, decimal LineTotal);

public sealed record VatBreakdownItem(int VatRate, decimal NetAmount, decimal VatAmount);

public sealed record InvoiceTotals(
    IReadOnlyList<InvoiceLineResult> Lines,
    decimal GrossTotal,
    decimal DiscountTotal,
    decimal NetTotal,
    decimal VatTotal,
    decimal GrandTotal,
    decimal WithholdingAmount,
    decimal PayableTotal,
    IReadOnlyList<VatBreakdownItem> VatBreakdown);

/// <summary>
/// Fatura toplamları (02-MIMARI.md §5). Toplamlar her zaman sunucuda bu sınıfla hesaplanır; istemcinin gönderdiği
/// toplam kullanılmaz. Kurallar (frontend <c>useInvoiceTotals</c> ile aynı, ortak test verisiyle doğrulanır):
/// <list type="bullet">
/// <item>brüt = miktar × birim fiyat → 2 hane</item>
/// <item>iskonto: oran ise brüt(yuvarlanmamış) × oran / 100 → 2 hane; tutar ise olduğu gibi (K-060)</item>
/// <item>satır net = brüt − iskonto; KDV = net × oran / 100 → 2 hane</item>
/// <item>toplamlar yuvarlanmış satırların toplamı; tevkifat = KDV toplamı × onda / 10 → 2 hane (K-058)</item>
/// <item>ödenecek = genel toplam − tevkifat (cari hareketine bu tutar yansır)</item>
/// </list>
/// Yuvarlama her yerde <see cref="MidpointRounding.AwayFromZero"/>.
/// </summary>
public static class InvoiceCalculator
{
    public static InvoiceLineResult CalculateLine(InvoiceLineInput line)
    {
        var rawGross = line.Quantity * line.UnitPrice;
        var gross = Money.RoundAmount(rawGross);
        var discount = line.DiscountType switch
        {
            DiscountType.Rate => Money.RoundAmount(rawGross * line.DiscountValue / 100m),
            DiscountType.Amount => Money.RoundAmount(line.DiscountValue),
            _ => 0m,
        };
        var net = gross - discount;
        var vat = Money.RoundAmount(net * line.VatRate / 100m);
        return new InvoiceLineResult(gross, discount, net, vat, net + vat);
    }

    public static InvoiceTotals Calculate(IReadOnlyList<InvoiceLineInput> lines, int? withholdingTenths)
    {
        var results = lines.Select(CalculateLine).ToList();

        var gross = Sum(results, r => r.GrossAmount);
        var discount = Sum(results, r => r.DiscountAmount);
        var net = Sum(results, r => r.NetAmount);
        var vat = Sum(results, r => r.VatAmount);
        var grand = (net + vat).Amount;
        var withholding = withholdingTenths is > 0 ? Money.RoundAmount(vat.Amount * withholdingTenths.Value / 10m) : 0m;

        var breakdown = lines
            .Zip(results, (input, result) => (input.VatRate, result))
            .GroupBy(x => x.VatRate)
            .OrderBy(g => g.Key)
            .Select(g => new VatBreakdownItem(g.Key, g.Sum(x => x.result.NetAmount), g.Sum(x => x.result.VatAmount)))
            .ToList();

        return new InvoiceTotals(results, gross.Amount, discount.Amount, net.Amount, vat.Amount, grand, withholding,
            grand - withholding, breakdown);
    }

    private static Money Sum(IEnumerable<InvoiceLineResult> results, Func<InvoiceLineResult, decimal> selector) =>
        results.Aggregate(Money.Zero(), (total, r) => total + Money.TryAmount(selector(r)));
}
