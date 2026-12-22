using Core.Domain.Entities;

namespace Murekkep.Domain.Entities;

/// <summary>Faturaya eklenen not. Fatura tutarını etkilemez (01-PROJE-TANIMI.md §6).</summary>
public class InvoiceNote : Entity<Guid>
{
    public const int TextMaxLength = 1000;

    public Guid InvoiceId { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Ekleyen kullanıcının adı (kullanıcı sonra değişse de notta yazdığı ad kalır).</summary>
    public string AuthorName { get; set; } = string.Empty;
}
