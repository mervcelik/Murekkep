namespace Murekkep.Application.Features.CariTransactions.Constants;

/// <summary>Cari hareket özelliğinin makine okunur hata kodları (ProblemDetails <c>errorCode</c>).</summary>
public static class CariTransactionErrors
{
    /// <summary>Faturaya bağlı hareket bu uçtan değiştirilemez/silinemez; fatura üzerinden yönetilir.</summary>
    public const string ManagedByInvoice = "TRANSACTION_MANAGED_BY_INVOICE";

    /// <summary>Elle devir hareketi devir ekranından yönetilir.</summary>
    public const string ManagedByCarryOver = "TRANSACTION_MANAGED_BY_CARRY_OVER";

    public const string NotFoundMessage = "Hareket bulunamadı.";
}
