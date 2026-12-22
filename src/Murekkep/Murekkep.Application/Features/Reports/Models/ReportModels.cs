using Core.Persistence.Paging;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Reports.Models;

/// <summary>
/// Sayfalı rapor yanıtı: liste alanları <c>GetListResponse</c> ile aynı, ek olarak filtrelenmiş kümenin tamamı
/// üzerinden hesaplanan <see cref="Summary"/>.
/// </summary>
public sealed record ReportListResponse<TRow, TSummary>
{
    public IReadOnlyList<TRow> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
    public bool HasPrevious { get; init; }
    public bool HasNext { get; init; }
    public required TSummary Summary { get; init; }

    public static ReportListResponse<TRow, TSummary> From(IPaginate<TRow> page, TSummary summary) => new()
    {
        Items = page.Items,
        Page = page.Page,
        PageSize = page.PageSize,
        TotalCount = page.TotalCount,
        TotalPages = page.TotalPages,
        HasPrevious = page.HasPrevious,
        HasNext = page.HasNext,
        Summary = summary,
    };
}

// ---------- Cari bakiye listesi ----------

/// <summary>Bakiye yönü filtresi. <see cref="All"/>: sıfır olmayan tüm bakiyeler.</summary>
public enum BalanceSide
{
    All = 0,
    /// <summary>Borçlu cariler (bakiye &gt; 0): bizim alacağımız.</summary>
    Debit = 1,
    /// <summary>Alacaklı cariler (bakiye &lt; 0): bizim borcumuz.</summary>
    Credit = 2,
}

/// <summary><see cref="AsOf"/> null ise tüm hareketler (cari kartındaki bakiye ile aynı).</summary>
public sealed record CariBalanceFilter(DateOnly? AsOf, BalanceSide Side, bool IncludeZero, string? Search);

public sealed record CariBalanceRow(
    Guid CariId, string Title, string TaxNumber, bool IsActive, decimal TotalDebit, decimal TotalCredit, decimal Balance);

/// <summary>Toplam alacak = borçlu carilerin bakiyeleri; toplam borç = alacaklı carilerin bakiyeleri (pozitif).</summary>
public sealed record CariBalanceSummary(int CariCount, decimal TotalReceivable, decimal TotalPayable, decimal NetBalance);

// ---------- Fatura listesi ----------

public sealed record InvoiceReportFilter(InvoiceDirection Direction, DateOnly From, DateOnly To, Guid? CariId, InvoiceKind? Kind);

/// <summary>Tutarlar işaretlidir: iade faturası eksi yazılır, böylece sütun toplamları özetle aynı olur.</summary>
public sealed record InvoiceReportRow(
    Guid Id, DateOnly InvoiceDate, string InvoiceNo, InvoiceKind Kind, DateOnly? DueDate, Guid CariId, string CariTitle,
    decimal NetTotal, decimal VatTotal, decimal GrandTotal, decimal WithholdingAmount, decimal PayableTotal);

public sealed record InvoiceReportSummary(
    int Count, int ReturnCount, decimal NetTotal, decimal VatTotal, decimal GrandTotal, decimal WithholdingTotal, decimal PayableTotal);

// ---------- Aylık alış/satış özeti ----------

/// <summary>KDV hariç (matrah), KDV ve KDV dahil; iadeler düşülmüş.</summary>
public sealed record VatSplit(decimal Net, decimal Vat, decimal Gross)
{
    public static readonly VatSplit Zero = new(0m, 0m, 0m);
}

public sealed record MonthlyRow(int Month, VatSplit Sales, VatSplit Purchases);

public sealed record MonthlyReport(int Year, IReadOnlyList<MonthlyRow> Months, VatSplit SalesTotal, VatSplit PurchasesTotal);

// ---------- KDV özeti ----------

public sealed record VatReportRow(InvoiceDirection Direction, int VatRate, decimal Net, decimal Vat);

public sealed record VatDirectionTotal(InvoiceDirection Direction, decimal Net, decimal Vat, decimal Withholding);

public sealed record VatReport(DateOnly From, DateOnly To, IReadOnlyList<VatReportRow> Rows, IReadOnlyList<VatDirectionTotal> Totals);

// ---------- Vade raporu ----------

public enum DueSide
{
    All = 0,
    /// <summary>Alacaklarımız: satış faturası, alınan çek, alınan senet.</summary>
    Receivable = 1,
    /// <summary>Borçlarımız: alış faturası, verilen çek, verilen senet.</summary>
    Payable = 2,
}

public enum DueKind
{
    All = 0,
    Invoice = 1,
    Cheque = 2,
    Note = 3,
}

public sealed record DueReportFilter(DateOnly From, DateOnly To, DueSide Side, DueKind Kind, Guid? CariId);

public sealed record DueReportRow(
    Guid TransactionId,
    TransactionType Type,
    TransactionSourceType SourceType,
    Guid SourceId,
    DateOnly DueDate,
    DateOnly Date,
    string? DocumentNo,
    Guid CariId,
    string CariTitle,
    decimal Amount,
    DueSide Side,
    /// <summary>Bugüne göre gün farkı; eksi: vadesi geçmiş.</summary>
    int DaysLeft);

public sealed record DueReportSummary(int Count, decimal ReceivableTotal, decimal PayableTotal, int OverdueCount, decimal OverdueTotal);

// ---------- Birim fiyat arama ----------

public sealed record UnitPriceFilter(string Query, InvoiceDirection? Direction, DateOnly? From, DateOnly? To, Guid? CariId);

public sealed record UnitPriceRow(
    Guid LineId,
    Guid InvoiceId,
    DateOnly InvoiceDate,
    string InvoiceNo,
    InvoiceDirection Direction,
    InvoiceKind Kind,
    Guid CariId,
    string CariTitle,
    string Description,
    decimal Quantity,
    string UnitName,
    decimal UnitPrice,
    DiscountType DiscountType,
    decimal DiscountValue,
    int VatRate);

/// <summary>
/// İstatistikler iade faturası kalemleri hariç hesaplanır (iade aynı fiyatı tekrar sayar). Ortalama, birim fiyatların
/// basit ortalamasıdır (birimler farklı olabildiği için miktar ağırlıklı değildir).
/// </summary>
public sealed record UnitPriceSummary(
    int Count, decimal? MinPrice, decimal? MaxPrice, decimal? AveragePrice, decimal? LastPrice, DateOnly? LastDate, decimal TotalQuantity);
