using Core.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Domain.Entities;

/// <summary>Fatura kalemi. Tutarlar <see cref="Invoice.Recalculate"/> ile dolar.</summary>
public class InvoiceLine : Entity<Guid>
{
    public const int DescriptionMaxLength = 500;

    public Guid InvoiceId { get; set; }
    public int LineNo { get; set; }

    /// <summary>Ürün veya hizmet adı.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Türkçe kurallarla küçük harfe çevrilmiş açıklama (birim fiyat araması, Faz 7).</summary>
    public string SearchText { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    /// <summary>UBL birim kodu (C62 vb.); "Diğer" seçildiyse null (K-062).</summary>
    public string? UnitCode { get; set; }

    /// <summary>Gösterilen birim adı (listedeki ad veya "Diğer" için serbest metin).</summary>
    public string UnitName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }
    public DiscountType DiscountType { get; set; }

    /// <summary>Oran ise yüzde (ör. 10), tutar ise TL.</summary>
    public decimal DiscountValue { get; set; }

    public int VatRate { get; set; }

    public decimal GrossAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal VatAmount { get; set; }
    public decimal LineTotal { get; set; }

    /// <summary>
    /// Arama metni: Türkçe kurallarla küçük harf (I→ı, İ→i), boşluklar tekleştirilmiş.
    /// Kültür ayarından bağımsızdır (sunucu tr-TR olmasa da aynı sonucu verir).
    /// </summary>
    public static string NormalizeSearchText(string text)
    {
        var lowered = text.Trim().Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant();
        return string.Join(' ', lowered.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
