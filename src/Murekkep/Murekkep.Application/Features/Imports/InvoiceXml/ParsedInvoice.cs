namespace Murekkep.Application.Features.Imports.InvoiceXml;

/// <summary>UBL-TR faturasındaki taraf (satıcı veya alıcı).</summary>
public sealed record ParsedParty(
    string? TaxNumber,
    string Title,
    string? TaxOffice,
    string? Email,
    string? Phone,
    string? Address,
    string? City,
    string? District);

/// <summary>XML'deki kalem; tutarlar XML'de yazdığı gibidir.</summary>
public sealed record ParsedLine(
    string Description,
    decimal Quantity,
    string? UnitCode,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal? DiscountRate,
    decimal? VatPercent,
    decimal LineExtensionAmount);

/// <summary>XML'in kendi toplamları (karşılaştırma için).</summary>
public sealed record ParsedTotals(
    decimal LineExtension,
    decimal TaxExclusive,
    decimal TaxInclusive,
    decimal Vat,
    decimal Withholding,
    decimal Payable);

public sealed record ParsedInvoice(
    string ProfileId,
    string TypeCode,
    string InvoiceNo,
    Guid? Ettn,
    DateOnly IssueDate,
    DateOnly? DueDate,
    string Currency,
    ParsedParty Supplier,
    ParsedParty Customer,
    IReadOnlyList<ParsedLine> Lines,
    decimal? WithholdingPercent,
    ParsedTotals Totals,
    IReadOnlyList<string> Notes);
