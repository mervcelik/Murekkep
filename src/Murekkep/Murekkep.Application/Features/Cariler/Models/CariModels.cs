namespace Murekkep.Application.Features.Cariler.Models;

/// <summary>Cari kartın kullanıcı tarafından girilen alanları. Zorunlu olanlar sadece ünvan ve vergi no.</summary>
public interface ICariInfo
{
    string Title { get; }
    string TaxNumber { get; }
    string? TaxOffice { get; }
    string? Email { get; }
    string? Phone { get; }
    string? Address { get; }
    string? City { get; }
    string? District { get; }
    string? ContactPerson { get; }
    string? Note { get; }
}

public sealed record CariDto(
    Guid Id,
    string Title,
    string TaxNumber,
    string? TaxOffice,
    string? Email,
    string? Phone,
    string? Address,
    string? City,
    string? District,
    string? ContactPerson,
    string? Note,
    string Currency,
    bool IsActive,
    DateTime CreatedAt);

public sealed record CariListItemDto(
    Guid Id,
    string Title,
    string TaxNumber,
    string? City,
    string? Phone,
    string? Email,
    bool IsActive);

/// <summary>Başka bir işlemin içinde açılan cari (XML'den fatura ile yeni cari, K-075; Excel aktarımı satırı).</summary>
public sealed record CariInputModel(
    string Title,
    string TaxNumber,
    string? TaxOffice,
    string? Email,
    string? Phone,
    string? Address,
    string? City,
    string? District,
    string? ContactPerson,
    string? Note) : ICariInfo;
