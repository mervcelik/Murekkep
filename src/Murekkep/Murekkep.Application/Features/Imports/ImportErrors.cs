namespace Murekkep.Application.Features.Imports;

/// <summary>Hızlı ekleme (XML ve Excel) hata kodları.</summary>
public static class ImportErrors
{
    public const string XmlInvalid = "INVOICE_XML_INVALID";
    public const string XmlUnsafe = "INVOICE_XML_UNSAFE";
    public const string XmlTooLarge = "INVOICE_XML_TOO_LARGE";
    public const string XmlCurrency = "INVOICE_XML_CURRENCY";
    public const string XmlNotOurs = "INVOICE_XML_NOT_OURS";
    public const string ExcelInvalid = "CARI_EXCEL_INVALID";
    public const string ExcelTooLarge = "CARI_EXCEL_TOO_LARGE";
    public const string ExcelTooManyRows = "CARI_EXCEL_TOO_MANY_ROWS";
    public const string ExcelHeaderMissing = "CARI_EXCEL_HEADER_MISSING";
    public const string ExcelEmpty = "CARI_EXCEL_EMPTY";
}
