namespace Core.Domain.Entities;

/// <summary>Silinince veritabanından kaldırılmayan, <see cref="DeletedAt"/> ile işaretlenen kayıtlar.</summary>
public interface ISoftDelete
{
    DateTime? DeletedAt { get; set; }
}
