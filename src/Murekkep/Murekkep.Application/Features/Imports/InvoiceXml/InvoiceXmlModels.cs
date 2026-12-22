using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Imports.InvoiceXml;

/// <summary>Önizleme uyarısı; kaydı engellemez, kullanıcı formda görür.</summary>
public sealed record ImportWarning(string Code, string Message);

/// <summary>
/// Forma dökülecek fatura taslağı. <see cref="CariId"/> doluysa cari bulundu; boşsa <see cref="NewCari"/> XML'den
/// doldurulmuştur ve fatura kaydedilirken cari de oluşturulur (K-075).
/// </summary>
public sealed record InvoiceXmlDraft(
    InvoiceDirection Direction,
    InvoiceKind Kind,
    string InvoiceNo,
    Guid? Ettn,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    int? WithholdingTenths,
    Guid? CariId,
    string? CariTitle,
    CariInputModel? NewCari,
    IReadOnlyList<InvoiceLineInputModel> Lines);

public sealed record InvoiceXmlTotals(decimal NetTotal, decimal VatTotal, decimal GrandTotal, decimal WithholdingAmount, decimal PayableTotal);

public sealed record InvoiceXmlPreviewDto(
    Guid FileId,
    string FileName,
    string ProfileId,
    string TypeCode,
    InvoiceXmlDraft Draft,
    InvoiceXmlTotals XmlTotals,
    InvoiceXmlTotals CalculatedTotals,
    IReadOnlyList<string> Notes,
    IReadOnlyList<ImportWarning> Warnings);

public static class ImportWarningCodes
{
    public const string CariNotFound = "CARI_NOT_FOUND";
    public const string CariInactive = "CARI_INACTIVE";
    public const string EttnExists = "ETTN_EXISTS";
    public const string InvoiceNoExists = "INVOICE_NO_EXISTS";
    public const string TotalMismatch = "TOTAL_MISMATCH";
    public const string UnsupportedVatRate = "UNSUPPORTED_VAT_RATE";
    public const string UnsupportedWithholding = "UNSUPPORTED_WITHHOLDING";
    public const string UnknownUnit = "UNKNOWN_UNIT";
    public const string Rounded = "ROUNDED";
}
