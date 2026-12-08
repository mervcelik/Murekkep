namespace Core.Domain.Entities;

/// <summary>Oluşturma ve güncelleme bilgisini taşıyan kayıtlar. Değerler kaydetme sırasında otomatik atanır.</summary>
public interface IAuditable
{
    DateTime CreatedAt { get; set; }
    Guid? CreatedBy { get; set; }
    DateTime? UpdatedAt { get; set; }
    Guid? UpdatedBy { get; set; }
}
