using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Statements.Models;

/// <summary>Hareket türlerinin Türkçe adları (PDF; ön yüzdeki <c>TRANSACTION_TYPE_LABELS</c> ile aynı).</summary>
public static class TransactionTypeLabels
{
    public static string Of(TransactionType type) => type switch
    {
        TransactionType.SalesInvoice => "Satış faturası",
        TransactionType.PurchaseInvoice => "Alış faturası",
        TransactionType.SalesReturnInvoice => "Satış iade faturası",
        TransactionType.PurchaseReturnInvoice => "Alış iade faturası",
        TransactionType.Collection => "Tahsilat",
        TransactionType.Payment => "Ödeme",
        TransactionType.ReceivedCheque => "Alınan çek",
        TransactionType.IssuedCheque => "Verilen çek",
        TransactionType.ReceivedNote => "Alınan senet",
        TransactionType.IssuedNote => "Verilen senet",
        TransactionType.DebitNote => "Borç dekontu",
        TransactionType.CreditNote => "Alacak dekontu",
        TransactionType.CarryOver => "Devir (açılış)",
        _ => type.ToString(),
    };
}
