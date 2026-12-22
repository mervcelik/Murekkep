using Murekkep.Domain.Enums;
using Murekkep.Domain.Invoices;
using Murekkep.Domain.Transactions;

namespace Murekkep.Domain.UnitTests.Transactions;

/// <summary>01-PROJE-TANIMI.md §5 tablosunun tamamı: her hareket türünün Borç/Alacak yönü.</summary>
public sealed class TransactionRulesTests
{
    [Theory]
    [InlineData(TransactionType.SalesInvoice, DebitCredit.Debit)]
    [InlineData(TransactionType.PurchaseInvoice, DebitCredit.Credit)]
    [InlineData(TransactionType.SalesReturnInvoice, DebitCredit.Credit)]
    [InlineData(TransactionType.PurchaseReturnInvoice, DebitCredit.Debit)]
    [InlineData(TransactionType.Collection, DebitCredit.Credit)]
    [InlineData(TransactionType.Payment, DebitCredit.Debit)]
    [InlineData(TransactionType.ReceivedCheque, DebitCredit.Credit)]
    [InlineData(TransactionType.IssuedCheque, DebitCredit.Debit)]
    [InlineData(TransactionType.ReceivedNote, DebitCredit.Credit)]
    [InlineData(TransactionType.IssuedNote, DebitCredit.Debit)]
    [InlineData(TransactionType.DebitNote, DebitCredit.Debit)]
    [InlineData(TransactionType.CreditNote, DebitCredit.Credit)]
    public void Her_tur_dogru_yonu_uretir(TransactionType type, DebitCredit expected) =>
        TransactionRules.DebitCreditOf(type).Should().Be(expected);

    [Fact]
    public void Devir_disindaki_tum_turler_tabloda_tanimli()
    {
        Enum.GetValues<TransactionType>().Where(TransactionRules.HasFixedDirection)
            .Should().AllSatisfy(t => FluentActions.Invoking(() => TransactionRules.DebitCreditOf(t)).Should().NotThrow());
        // Devrin yönü tutarın işaretinden gelir; sabit tablodan sorulursa hata verir.
        FluentActions.Invoking(() => TransactionRules.DebitCreditOf(TransactionType.CarryOver)).Should().Throw<InvalidOperationException>();
        TransactionRules.IsManual(TransactionType.CarryOver).Should().BeFalse();
    }

    [Theory]
    [InlineData(InvoiceDirection.Sales, InvoiceKind.Normal)]
    [InlineData(InvoiceDirection.Purchase, InvoiceKind.Normal)]
    [InlineData(InvoiceDirection.Sales, InvoiceKind.Return)]
    [InlineData(InvoiceDirection.Purchase, InvoiceKind.Return)]
    public void Fatura_kurali_ile_hareket_kurali_ayni_yonu_verir(InvoiceDirection direction, InvoiceKind kind) =>
        TransactionRules.DebitCreditOf(InvoiceRules.TransactionTypeOf(direction, kind))
            .Should().Be(InvoiceRules.DebitCreditOf(direction, kind));

    [Fact]
    public void Fatura_turleri_elle_girilemez()
    {
        TransactionRules.IsManual(TransactionType.SalesInvoice).Should().BeFalse();
        TransactionRules.IsManual(TransactionType.PurchaseReturnInvoice).Should().BeFalse();
        TransactionRules.ManualTypes.Should().HaveCount(8).And.AllSatisfy(t => TransactionRules.IsManual(t).Should().BeTrue());
    }

    [Theory]
    [InlineData(TransactionType.Collection, true, false)]
    [InlineData(TransactionType.Payment, true, false)]
    [InlineData(TransactionType.ReceivedCheque, false, true)]
    [InlineData(TransactionType.IssuedCheque, false, true)]
    [InlineData(TransactionType.ReceivedNote, false, true)]
    [InlineData(TransactionType.IssuedNote, false, true)]
    [InlineData(TransactionType.DebitNote, false, false)]
    [InlineData(TransactionType.CreditNote, false, false)]
    public void Ture_ozel_alanlar(TransactionType type, bool paymentMethod, bool instrument)
    {
        TransactionRules.HasPaymentMethod(type).Should().Be(paymentMethod);
        TransactionRules.HasInstrument(type).Should().Be(instrument);
    }

    [Theory]
    [InlineData(DebitCredit.Debit, 100.25, 100.25)]
    [InlineData(DebitCredit.Credit, 100.25, -100.25)]
    public void Bakiye_katkisi_borc_arti_alacak_eksi(DebitCredit dc, decimal amount, decimal expected) =>
        TransactionRules.Signed(dc, amount).Should().Be(expected);
}
