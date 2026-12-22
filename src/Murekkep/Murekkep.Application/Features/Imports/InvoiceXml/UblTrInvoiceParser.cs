using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Core.CrossCuttingConcerns.Exceptions;

namespace Murekkep.Application.Features.Imports.InvoiceXml;

/// <summary>
/// e-Arşiv / e-Fatura (UBL-TR 2.1 <c>Invoice</c>) okuyucu. Sadece forma dökülecek alanları okur;
/// imza, gömülü XSLT ve diğer uzantılar yok sayılır.
/// Güvenlik: DTD yasak, dış kaynak çözümleyici yok (XXE ve "billion laughs" engellenir).
/// </summary>
public static class UblTrInvoiceParser
{
    private static readonly XNamespace Inv = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>KDV'nin UBL-TR vergi türü kodu.</summary>
    private const string VatTaxTypeCode = "0015";

    public static ParsedInvoice Parse(Stream xml)
    {
        var root = Load(xml).Root;
        if (root is null || root.Name != Inv + "Invoice")
            throw Invalid("Dosya bir e-Arşiv / e-Fatura (UBL-TR) XML'i değil.");

        var lines = root.Elements(Cac + "InvoiceLine").Select(ParseLine).ToList();
        if (lines.Count == 0) throw Invalid("XML'de fatura kalemi yok.");

        var monetary = root.Element(Cac + "LegalMonetaryTotal");
        var withholding = root.Elements(Cac + "WithholdingTaxTotal").ToList();

        return new ParsedInvoice(
            ProfileId: Text(root, Cbc + "ProfileID") ?? string.Empty,
            TypeCode: (Text(root, Cbc + "InvoiceTypeCode") ?? "SATIS").ToUpperInvariant(),
            InvoiceNo: Text(root, Cbc + "ID") ?? throw Invalid("XML'de fatura numarası (cbc:ID) yok."),
            Ettn: Guid.TryParse(Text(root, Cbc + "UUID"), out var ettn) && ettn != Guid.Empty ? ettn : null,
            IssueDate: Date(Text(root, Cbc + "IssueDate")) ?? throw Invalid("XML'de geçerli bir fatura tarihi (cbc:IssueDate) yok."),
            DueDate: Date(root.Elements(Cac + "PaymentMeans").Select(p => Text(p, Cbc + "PaymentDueDate")).FirstOrDefault(d => d is not null)),
            Currency: (Text(root, Cbc + "DocumentCurrencyCode") ?? "TRY").ToUpperInvariant(),
            Supplier: ParseParty(root.Element(Cac + "AccountingSupplierParty"), "satıcı"),
            Customer: ParseParty(root.Element(Cac + "AccountingCustomerParty"), "alıcı"),
            Lines: lines,
            WithholdingPercent: withholding
                .SelectMany(w => w.Elements(Cac + "TaxSubtotal"))
                .Select(s => Number(Text(s, Cbc + "Percent")))
                .FirstOrDefault(p => p is > 0),
            Totals: new ParsedTotals(
                LineExtension: Number(Text(monetary, Cbc + "LineExtensionAmount")) ?? 0,
                TaxExclusive: Number(Text(monetary, Cbc + "TaxExclusiveAmount")) ?? 0,
                TaxInclusive: Number(Text(monetary, Cbc + "TaxInclusiveAmount")) ?? 0,
                Vat: VatAmount(root.Elements(Cac + "TaxTotal")),
                Withholding: withholding.Sum(w => Number(Text(w, Cbc + "TaxAmount")) ?? 0),
                Payable: Number(Text(monetary, Cbc + "PayableAmount")) ?? 0),
            Notes: root.Elements(Cbc + "Note").Select(n => n.Value.Trim()).Where(n => n.Length > 0).ToList());
    }

    private static XDocument Load(Stream xml)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 0,
            IgnoreComments = true,
            IgnoreProcessingInstructions = true,
        };
        try
        {
            using var reader = XmlReader.Create(xml, settings);
            return XDocument.Load(reader, LoadOptions.None);
        }
        catch (XmlException ex) when (ex.Message.Contains("DTD", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(ImportErrors.XmlUnsafe, "Güvenlik nedeniyle DTD içeren XML dosyaları kabul edilmez.");
        }
        catch (XmlException ex)
        {
            throw Invalid($"XML okunamadı (satır {ex.LineNumber}, sütun {ex.LinePosition}). Dosya bozuk olabilir.");
        }
    }

    private static ParsedParty ParseParty(XElement? accounting, string role)
    {
        var party = accounting?.Element(Cac + "Party") ?? throw Invalid($"XML'de {role} bilgisi yok.");

        var ids = party.Elements(Cac + "PartyIdentification").Select(p => p.Element(Cbc + "ID")).OfType<XElement>().ToList();
        var taxId = ids.FirstOrDefault(i => (string?)i.Attribute("schemeID") is "VKN" or "TCKN")?.Value.Trim();

        var person = party.Element(Cac + "Person");
        var personName = Join(" ", Text(person, Cbc + "FirstName"), Text(person, Cbc + "MiddleName"), Text(person, Cbc + "FamilyName"));
        var title = Text(party.Element(Cac + "PartyName"), Cbc + "Name") ?? personName ?? taxId ?? string.Empty;

        var address = party.Element(Cac + "PostalAddress");
        var buildingNo = Text(address, Cbc + "BuildingNumber");
        var room = Text(address, Cbc + "Room");
        var addressLine = Join(" ",
            Text(address, Cbc + "Region"),
            Text(address, Cbc + "StreetName"),
            Text(address, Cbc + "BuildingName"),
            buildingNo is null ? null : $"No:{buildingNo}",
            room is null ? null : $"D:{room}");

        var contact = party.Element(Cac + "Contact");
        return new ParsedParty(
            TaxNumber: string.IsNullOrEmpty(taxId) ? null : taxId,
            Title: title,
            TaxOffice: Text(party.Element(Cac + "PartyTaxScheme")?.Element(Cac + "TaxScheme"), Cbc + "Name"),
            Email: Text(contact, Cbc + "ElectronicMail"),
            Phone: Text(contact, Cbc + "Telephone"),
            Address: addressLine,
            City: Text(address, Cbc + "CityName"),
            District: Text(address, Cbc + "CitySubdivisionName"));
    }

    private static ParsedLine ParseLine(XElement line)
    {
        var quantityElement = line.Element(Cbc + "InvoicedQuantity");
        var discounts = line.Elements(Cac + "AllowanceCharge")
            .Where(a => !string.Equals(Text(a, Cbc + "ChargeIndicator"), "true", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var discountAmount = discounts.Sum(a => Number(Text(a, Cbc + "Amount")) ?? 0);
        var factor = discounts.Count == 1 ? Number(Text(discounts[0], Cbc + "MultiplierFactorNumeric")) : null;

        var vatPercent = line.Element(Cac + "TaxTotal")?.Elements(Cac + "TaxSubtotal")
            .Where(IsVat)
            .Select(s => Number(Text(s, Cbc + "Percent")))
            .FirstOrDefault();

        var item = line.Element(Cac + "Item");
        return new ParsedLine(
            Description: Text(item, Cbc + "Name") ?? Text(item, Cbc + "Description") ?? string.Empty,
            Quantity: Number(quantityElement?.Value) ?? 0,
            UnitCode: ((string?)quantityElement?.Attribute("unitCode"))?.Trim(),
            UnitPrice: Number(Text(line.Element(Cac + "Price"), Cbc + "PriceAmount")) ?? 0,
            DiscountAmount: discountAmount,
            DiscountRate: factor is > 0 ? factor * 100 : null,
            VatPercent: vatPercent,
            LineExtensionAmount: Number(Text(line, Cbc + "LineExtensionAmount")) ?? 0);
    }

    private static decimal VatAmount(IEnumerable<XElement> taxTotals) =>
        taxTotals.SelectMany(t => t.Elements(Cac + "TaxSubtotal")).Where(IsVat).Sum(s => Number(Text(s, Cbc + "TaxAmount")) ?? 0);

    /// <summary>Vergi türü kodu yoksa KDV sayılır (bazı üreticiler yazmıyor).</summary>
    private static bool IsVat(XElement taxSubtotal)
    {
        var code = Text(taxSubtotal.Element(Cac + "TaxCategory")?.Element(Cac + "TaxScheme"), Cbc + "TaxTypeCode");
        return code is null or VatTaxTypeCode;
    }

    private static string? Text(XElement? parent, XName name)
    {
        var value = parent?.Element(name)?.Value.Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private static string? Join(string separator, params string?[] parts)
    {
        var joined = string.Join(separator, parts.Where(p => !string.IsNullOrWhiteSpace(p)));
        return joined.Length == 0 ? null : joined;
    }

    private static decimal? Number(string? value) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;

    private static DateOnly? Date(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    private static BusinessException Invalid(string message) => new(ImportErrors.XmlInvalid, message);
}
