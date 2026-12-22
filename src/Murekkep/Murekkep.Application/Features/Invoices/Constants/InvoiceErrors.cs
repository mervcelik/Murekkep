namespace Murekkep.Application.Features.Invoices.Constants;

/// <summary>Fatura özelliğinin makine okunur hata kodları (ProblemDetails <c>errorCode</c>).</summary>
public static class InvoiceErrors
{
    public const string InvoiceNoExists = "INVOICE_NO_EXISTS";
    public const string EttnExists = "INVOICE_ETTN_EXISTS";
    public const string InvalidPdf = "OFFICIAL_PDF_INVALID";
    public const string PdfTooLarge = "OFFICIAL_PDF_TOO_LARGE";
    public const string PdfNotFound = "OFFICIAL_PDF_NOT_FOUND";

    public const string NotFoundMessage = "Fatura bulunamadı.";
}
