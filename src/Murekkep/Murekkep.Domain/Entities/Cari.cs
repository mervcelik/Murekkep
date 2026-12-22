using Core.Domain.Entities;
using Murekkep.Domain.Common;

namespace Murekkep.Domain.Entities;

/// <summary>
/// Cari kart (01-PROJE-TANIMI.md §4). Bir cari hem müşteri hem tedarikçi olabilir; tür alanı yoktur (K-056).
/// Aynı şirkette aynı vergi numarasıyla ikinci cari açılamaz (K-055). Bakiye kartta tutulmaz, hareketlerden hesaplanır.
/// </summary>
public class Cari : Entity<Guid>, ITenantEntity
{
    public const int TitleMaxLength = 250;
    public const int TaxOfficeMaxLength = 100;
    public const int EmailMaxLength = 256;
    public const int PhoneMaxLength = 30;
    public const int AddressMaxLength = 500;
    public const int CityMaxLength = 50;
    public const int DistrictMaxLength = 50;
    public const int ContactPersonMaxLength = 150;
    public const int NoteMaxLength = 2000;
    public const string DefaultCurrency = "TRY";

    public Guid CompanyId { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>VKN (10) veya TCKN (11).</summary>
    public string TaxNumber { get; set; } = string.Empty;

    public string? TaxOffice { get; set; }

    /// <summary>Tek adres (K-057).</summary>
    public string? Email { get; set; }

    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? District { get; set; }
    public string? ContactPerson { get; set; }
    public string? Note { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Şimdilik her zaman TRY; ileride dövizli cari için (02-MIMARI.md §5).</summary>
    public string Currency { get; set; } = DefaultCurrency;
}
