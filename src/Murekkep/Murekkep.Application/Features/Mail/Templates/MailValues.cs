using System.Globalization;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Mail.Templates;

/// <summary>Yer tutucu değerleri (tr-TR biçimi: <c>1.234,56 ₺</c>, <c>18.12.2026</c>).</summary>
public static class MailValues
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static string Money(decimal value) => value.ToString("N2", Tr) + " ₺";

    public static string Date(DateOnly? value) => value?.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) ?? "-";

    /// <summary>Ekstre bakiyesi: pozitif = borç (B), negatif = alacak (A) — ekstre PDF'iyle aynı gösterim.</summary>
    public static string Balance(decimal value) => value switch
    {
        > 0 => Money(value) + " (B)",
        < 0 => Money(-value) + " (A)",
        _ => Money(0),
    };

    public static Dictionary<string, string> Company(Company company) =>
        new() { [MailPlaceholders.SirketUnvan] = company.Title };

    public static Dictionary<string, string> ForInvoice(Company company, Invoice invoice, string cariTitle)
    {
        var values = Company(company);
        values[MailPlaceholders.CariUnvan] = cariTitle;
        values[MailPlaceholders.FaturaNo] = invoice.InvoiceNo;
        values[MailPlaceholders.FaturaTarihi] = Date(invoice.InvoiceDate);
        values[MailPlaceholders.VadeTarihi] = Date(invoice.DueDate);
        values[MailPlaceholders.GenelToplam] = Money(invoice.GrandTotal);
        return values;
    }

    public static Dictionary<string, string> ForStatement(Company company, string cariTitle, int year, decimal closingBalance)
    {
        var values = Company(company);
        values[MailPlaceholders.CariUnvan] = cariTitle;
        values[MailPlaceholders.Yil] = year.ToString(CultureInfo.InvariantCulture);
        values[MailPlaceholders.Bakiye] = Balance(closingBalance);
        return values;
    }
}
