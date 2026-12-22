using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Transactions;

/// <summary>Hareket türünün cari hesaba etkisi ve türe özel alanlar (01-PROJE-TANIMI.md §5).</summary>
public static class TransactionRules
{
    /// <summary>Elle girilen türler (faturaya bağlı türler fatura üzerinden yönetilir).</summary>
    public static readonly IReadOnlyList<TransactionType> ManualTypes =
    [
        TransactionType.Collection,
        TransactionType.Payment,
        TransactionType.ReceivedCheque,
        TransactionType.IssuedCheque,
        TransactionType.ReceivedNote,
        TransactionType.IssuedNote,
        TransactionType.DebitNote,
        TransactionType.CreditNote,
    ];

    public static bool IsManual(TransactionType type) => ManualTypes.Contains(type);

    /// <summary>Yönü türünden belli olan türler (devir hariç: yönü bakiyenin işaretinden gelir).</summary>
    public static bool HasFixedDirection(TransactionType type) => type != TransactionType.CarryOver;

    /// <summary>
    /// Borç: satış faturası, alış iade, ödeme, verilen çek/senet, borç dekontu.
    /// Alacak: alış faturası, satış iade, tahsilat, alınan çek/senet, alacak dekontu.
    /// </summary>
    public static DebitCredit DebitCreditOf(TransactionType type) => type switch
    {
        TransactionType.SalesInvoice => DebitCredit.Debit,
        TransactionType.PurchaseReturnInvoice => DebitCredit.Debit,
        TransactionType.Payment => DebitCredit.Debit,
        TransactionType.IssuedCheque => DebitCredit.Debit,
        TransactionType.IssuedNote => DebitCredit.Debit,
        TransactionType.DebitNote => DebitCredit.Debit,
        TransactionType.PurchaseInvoice => DebitCredit.Credit,
        TransactionType.SalesReturnInvoice => DebitCredit.Credit,
        TransactionType.Collection => DebitCredit.Credit,
        TransactionType.ReceivedCheque => DebitCredit.Credit,
        TransactionType.ReceivedNote => DebitCredit.Credit,
        TransactionType.CreditNote => DebitCredit.Credit,
        TransactionType.CarryOver => throw new InvalidOperationException("Devrin yönü tutarın işaretinden gelir (CarryOverRules)."),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Bilinmeyen hareket türü."),
    };

    /// <summary>Tahsilat ve ödemede ödeme şekli zorunludur; diğer türlerde girilmez.</summary>
    public static bool HasPaymentMethod(TransactionType type) =>
        type is TransactionType.Collection or TransactionType.Payment;

    public static bool IsCheque(TransactionType type) =>
        type is TransactionType.ReceivedCheque or TransactionType.IssuedCheque;

    public static bool IsNote(TransactionType type) =>
        type is TransactionType.ReceivedNote or TransactionType.IssuedNote;

    /// <summary>Çek ve senet detay (no, banka, vade…) taşır (K-035).</summary>
    public static bool HasInstrument(TransactionType type) => IsCheque(type) || IsNote(type);

    /// <summary>Bakiyeye katkı: Borç +, Alacak −.</summary>
    public static decimal Signed(DebitCredit debitCredit, decimal amount) =>
        debitCredit == DebitCredit.Debit ? amount : -amount;
}
