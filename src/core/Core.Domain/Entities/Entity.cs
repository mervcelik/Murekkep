namespace Core.Domain.Entities;

/// <summary>
/// Tüm entity'lerin temel sınıfı: kimlik, denetim (oluşturma/güncelleme) ve yumuşak silme alanları.
/// Zaman alanları UTC'dir.
/// </summary>
public abstract class Entity<TId> : IAuditable, ISoftDelete
    where TId : notnull
{
    public TId Id { get; set; } = default!;

    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTime? DeletedAt { get; set; }

    public bool IsDeleted => DeletedAt is not null;
}
