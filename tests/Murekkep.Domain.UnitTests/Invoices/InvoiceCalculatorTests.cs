using System.Text.Json;
using System.Text.Json.Serialization;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Invoices;

namespace Murekkep.Domain.UnitTests.Invoices;

/// <summary>Ortak test verisiyle (tests/shared/invoice-calculation-cases.json) tablo güdümlü hesaplama testleri.</summary>
public sealed class InvoiceCalculatorTests
{
    private sealed record CaseFile(List<CalcCase> Cases);

    public sealed record CalcCase(string Name, int? WithholdingTenths, List<CaseLine> Lines, Expected Expected)
    {
        public override string ToString() => Name;
    }

    public sealed record CaseLine(decimal Quantity, decimal UnitPrice, DiscountType DiscountType, decimal DiscountValue, int VatRate);

    public sealed record Expected(
        List<InvoiceLineResult> Lines,
        decimal GrossTotal,
        decimal DiscountTotal,
        decimal NetTotal,
        decimal VatTotal,
        decimal GrandTotal,
        decimal WithholdingAmount,
        decimal PayableTotal,
        List<VatBreakdownItem> VatBreakdown);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static TheoryData<CalcCase> Cases()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "invoice-calculation-cases.json");
        var file = JsonSerializer.Deserialize<CaseFile>(File.ReadAllText(path), JsonOptions)!;
        return [.. file.Cases];
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Ortak_test_verisindeki_sonucu_uretir(CalcCase c)
    {
        var totals = InvoiceCalculator.Calculate(
            c.Lines.Select(l => new InvoiceLineInput(l.Quantity, l.UnitPrice, l.DiscountType, l.DiscountValue, l.VatRate)).ToList(),
            c.WithholdingTenths);

        totals.Lines.Should().Equal(c.Expected.Lines);
        totals.GrossTotal.Should().Be(c.Expected.GrossTotal);
        totals.DiscountTotal.Should().Be(c.Expected.DiscountTotal);
        totals.NetTotal.Should().Be(c.Expected.NetTotal);
        totals.VatTotal.Should().Be(c.Expected.VatTotal);
        totals.GrandTotal.Should().Be(c.Expected.GrandTotal);
        totals.WithholdingAmount.Should().Be(c.Expected.WithholdingAmount);
        totals.PayableTotal.Should().Be(c.Expected.PayableTotal);
        totals.VatBreakdown.Should().Equal(c.Expected.VatBreakdown);
    }

    [Fact]
    public void Ortak_test_verisi_bos_degildir() => Cases().Count.Should().BeGreaterThanOrEqualTo(8);

    [Theory]
    [InlineData(InvoiceDirection.Sales, InvoiceKind.Normal, DebitCredit.Debit, TransactionType.SalesInvoice)]
    [InlineData(InvoiceDirection.Purchase, InvoiceKind.Normal, DebitCredit.Credit, TransactionType.PurchaseInvoice)]
    [InlineData(InvoiceDirection.Sales, InvoiceKind.Return, DebitCredit.Credit, TransactionType.SalesReturnInvoice)]
    [InlineData(InvoiceDirection.Purchase, InvoiceKind.Return, DebitCredit.Debit, TransactionType.PurchaseReturnInvoice)]
    public void Fatura_yonu_ve_tipi_cari_hesaba_dogru_yonde_yansir(
        InvoiceDirection direction, InvoiceKind kind, DebitCredit expected, TransactionType expectedType)
    {
        InvoiceRules.DebitCreditOf(direction, kind).Should().Be(expected);
        InvoiceRules.TransactionTypeOf(direction, kind).Should().Be(expectedType);
    }

    [Fact]
    public void Iade_faturasi_ayni_kurallarla_hesaplanir_sadece_yonu_farklidir()
    {
        var invoice = new Entities.Invoice
        {
            Direction = InvoiceDirection.Sales,
            Kind = InvoiceKind.Return,
            Lines = [new Entities.InvoiceLine { LineNo = 1, Quantity = 2, UnitPrice = 50, VatRate = 20 }],
        };

        invoice.Recalculate();

        invoice.PayableTotal.Should().Be(120m);
        invoice.PayableTotalTry.Should().Be(120m);
        invoice.Lines[0].LineTotal.Should().Be(120m);
        invoice.DebitCredit.Should().Be(DebitCredit.Credit);
    }
}
