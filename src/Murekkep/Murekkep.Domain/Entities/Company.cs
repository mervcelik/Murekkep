using Core.Domain.Entities;

namespace Murekkep.Domain.Entities;

/// <summary>Kiracı: admin panelinden açılan şirket (K-031). Pasif şirketin kullanıcıları giriş yapamaz.</summary>
public class Company : Entity<Guid>
{
    public const int TitleMaxLength = 250;

    public string Title { get; set; } = string.Empty;

    /// <summary>VKN (10) veya TCKN (11).</summary>
    public string TaxNumber { get; set; } = string.Empty;

    public string? TaxOffice { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? District { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Ekstre PDF başlığındaki logo (K-068); <see cref="StoredFile"/> kaydı, kalıcı.</summary>
    public Guid? LogoFileId { get; set; }

    public ICollection<User> Users { get; set; } = [];
}
