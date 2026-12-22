namespace Murekkep.Application.Features.Companies.Models;

/// <summary>Şirket bilgileri (01-PROJE-TANIMI.md §2). Şirket kullanıcısı ve admin aynı alanları düzenler.</summary>
public interface ICompanyInfo
{
    string Title { get; }
    string TaxNumber { get; }
    string? TaxOffice { get; }
    string? Address { get; }
    string? City { get; }
    string? District { get; }
    string? Phone { get; }
    string? Email { get; }
}

public sealed record CompanyDto(
    Guid Id,
    string Title,
    string TaxNumber,
    string? TaxOffice,
    string? Address,
    string? City,
    string? District,
    string? Phone,
    string? Email,
    bool IsActive,
    bool HasLogo);
