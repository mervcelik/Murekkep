using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Invoices;

/// <summary>Faturanın cari hesaba etkisi (01-PROJE-TANIMI.md §5).</summary>
public static class InvoiceRules
{
    /// <summary>Satış → Borç, alış → Alacak, satış iade → Alacak, alış iade → Borç.</summary>
    public static DebitCredit DebitCreditOf(InvoiceDirection direction, InvoiceKind kind) =>
        (direction, kind) switch
        {
            (InvoiceDirection.Sales, InvoiceKind.Normal) => DebitCredit.Debit,
            (InvoiceDirection.Purchase, InvoiceKind.Normal) => DebitCredit.Credit,
            (InvoiceDirection.Sales, InvoiceKind.Return) => DebitCredit.Credit,
            (InvoiceDirection.Purchase, InvoiceKind.Return) => DebitCredit.Debit,
            _ => throw new ArgumentOutOfRangeException(nameof(direction)),
        };

    public static TransactionType TransactionTypeOf(InvoiceDirection direction, InvoiceKind kind) =>
        (direction, kind) switch
        {
            (InvoiceDirection.Sales, InvoiceKind.Normal) => TransactionType.SalesInvoice,
            (InvoiceDirection.Purchase, InvoiceKind.Normal) => TransactionType.PurchaseInvoice,
            (InvoiceDirection.Sales, InvoiceKind.Return) => TransactionType.SalesReturnInvoice,
            (InvoiceDirection.Purchase, InvoiceKind.Return) => TransactionType.PurchaseReturnInvoice,
            _ => throw new ArgumentOutOfRangeException(nameof(direction)),
        };

    /// <summary>Geçerli KDV oranları (01-PROJE-TANIMI.md §6).</summary>
    public static readonly IReadOnlySet<int> VatRates = new HashSet<int> { 0, 1, 10, 20 };

    /// <summary>Tevkifat oranı onda bir cinsinden: 2/10 … 10/10 (K-058).</summary>
    public const int MinWithholdingTenths = 1;
    public const int MaxWithholdingTenths = 10;
}
