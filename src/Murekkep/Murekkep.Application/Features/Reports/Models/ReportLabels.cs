using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Reports.Models;

/// <summary>Excel çıktısındaki Türkçe etiketler (ekrandakilerle aynı).</summary>
public static class ReportLabels
{
    private static readonly string[] MonthNames =
        ["Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"];

    public static string Month(int month) => MonthNames[month - 1];

    public static string Direction(InvoiceDirection direction) => direction == InvoiceDirection.Sales ? "Satış" : "Alış";

    public static string Kind(InvoiceKind kind) => kind == InvoiceKind.Return ? "İade" : "Normal";

    public static string Side(DueSide side) => side == DueSide.Receivable ? "Alacak" : "Borç";

    public static string Date(DateOnly date) => date.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture);

    public static string Range(DateOnly from, DateOnly to) => $"{Date(from)} – {Date(to)}";

    private static readonly System.Globalization.CultureInfo Tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Bilgi satırları için: 1.234,56 TL.</summary>
    public static string Money(decimal amount) => amount.ToString("N2", Tr) + " TL";

    public static string FileDate(DateOnly date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
