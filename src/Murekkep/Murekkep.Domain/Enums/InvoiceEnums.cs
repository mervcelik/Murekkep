namespace Murekkep.Domain.Enums;

/// <summary>Faturanın yönü: şirketin kestiği (satış) veya şirkete kesilen (alış).</summary>
public enum InvoiceDirection
{
    Sales = 1,
    Purchase = 2,
}

public enum InvoiceKind
{
    Normal = 1,
    Return = 2,
}

/// <summary>Faturanın nasıl girildiği (K-034).</summary>
public enum InvoiceSource
{
    Manual = 1,
    Xml = 2,
}

/// <summary>Kalem iskontosu (K-060).</summary>
public enum DiscountType
{
    None = 0,
    Rate = 1,
    Amount = 2,
}

/// <summary>Cari hesaba etki (şirketin bakış açısıyla). Bakiye = Σ Borç − Σ Alacak.</summary>
public enum DebitCredit
{
    Debit = 1,
    Credit = 2,
}

/// <summary>
/// Cari hareket türleri (01-PROJE-TANIMI.md §5). Fatura türleri faturayla otomatik oluşur; diğerleri elle girilir.
/// <see cref="CarryOver"/> sadece elle girilen devirde (önceki yıl verisi yokken açılış bakiyesi) oluşur (K-036).
/// </summary>
public enum TransactionType
{
    SalesInvoice = 1,
    PurchaseInvoice = 2,
    SalesReturnInvoice = 3,
    PurchaseReturnInvoice = 4,
    Collection = 5,
    Payment = 6,
    ReceivedCheque = 7,
    IssuedCheque = 8,
    ReceivedNote = 9,
    IssuedNote = 10,
    DebitNote = 11,
    CreditNote = 12,
    CarryOver = 13,
}

/// <summary>Tahsilat/ödemenin şekli (K-064: kasa/banka hesabı tutulmaz, sadece şekil).</summary>
public enum PaymentMethod
{
    Cash = 1,
    BankTransfer = 2,
    CreditCard = 3,
}

/// <summary>Hareketi üreten kaydın türü. <see cref="Manual"/>: hareketin kendisi kayıttır (SourceId = Id).</summary>
public enum TransactionSourceType
{
    Invoice = 1,
    Manual = 2,

    /// <summary>Elle girilen devir (SourceId = devir kaydının Id'si); devir ekranından yönetilir.</summary>
    CarryOver = 3,
}

/// <summary>Devir kaydının kaynağı (02-MIMARI.md §7).</summary>
public enum CarryOverSource
{
    /// <summary>"Devir yap" ile önceki yılların hareketlerinden hesaplanır.</summary>
    Calculated = 1,

    /// <summary>Önceki yıl verisi olmayan cari için kullanıcının girdiği açılış bakiyesi.</summary>
    Manual = 2,
}

/// <summary>Depodaki dosyanın türü; saklama süresi buna göre belirlenir (02-MIMARI.md §8).</summary>
public enum StoredFileKind
{
    OfficialInvoicePdf = 1,
    Statement = 2,
    Zip = 3,
    ImportXml = 4,
    ImportExcel = 5,

    /// <summary>Şirket logosu (K-068); kalıcı.</summary>
    CompanyLogo = 6,
}

/// <summary>Arka planda hazırlanan dışa aktarma işinin türü.</summary>
public enum ExportJobKind
{
    /// <summary>Seçilen yılın tüm cari ekstreleri tek ZIP'te (K-069).</summary>
    StatementsZip = 1,
}

public enum ExportJobStatus
{
    Queued = 1,
    Running = 2,
    Completed = 3,
    Failed = 4,
}
