namespace Murekkep.Application.Features.Admin.Models;

/// <summary>Admin şirket listesi satırı (01-PROJE-TANIMI.md §12).</summary>
public sealed record AdminCompanyListItemDto(
    Guid Id,
    string Title,
    string TaxNumber,
    int UserCount,
    DateTime CreatedAt,
    bool IsActive);

public sealed record AdminCompanyDto(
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
    int UserCount,
    DateTime CreatedAt);

public sealed record AdminUserDto(
    Guid Id,
    string FullName,
    string Email,
    bool IsActive,
    bool MustChangePassword,
    DateTime? LastLoginAt,
    DateTime CreatedAt);
