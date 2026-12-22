namespace Murekkep.Domain.Invoices;

/// <summary>
/// Kalem birimleri (K-062): UBL birim kodu → Türkçe ad. Listede olmayan birim "Diğer" ile serbest metin girilir
/// (kod boş, ad dolu). e-Arşiv XML'indeki kodlarla birebir eşleşir.
/// </summary>
public static class UnitCodes
{
    public const int NameMaxLength = 30;

    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["C62"] = "Adet",
        ["KGM"] = "Kg",
        ["HUR"] = "Saat",
        ["LTR"] = "Litre",
        ["MTR"] = "Metre",
        ["MTK"] = "m²",
        ["MTQ"] = "m³",
        ["DAY"] = "Gün",
        ["MON"] = "Ay",
        ["PA"] = "Paket",
        ["BX"] = "Kutu",
        ["SET"] = "Set",
        ["TNE"] = "Ton",
        ["KWH"] = "kWh",
    };

    public static bool IsKnown(string? code) => code is not null && All.ContainsKey(code);
}
