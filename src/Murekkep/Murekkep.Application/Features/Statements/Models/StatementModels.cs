using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Statements.Models;

public sealed record StatementCompanyDto(
    string Title, string TaxNumber, string? TaxOffice, string? Address, string? City, string? District, string? Phone, string? Email);

public sealed record StatementCariDto(
    Guid Id, string Title, string TaxNumber, string? TaxOffice, string? Address, string? City, string? District);

/// <summary>Ekstre satırı. <c>Balance</c>: satır sonrası yürüyen bakiye (pozitif = borç/B, negatif = alacak/A).</summary>
public sealed record StatementRowDto(
    Guid Id,
    DateOnly Date,
    string? DocumentNo,
    TransactionType Type,
    string TypeLabel,
    string? Description,
    DateOnly? DueDate,
    decimal Debit,
    decimal Credit,
    decimal Balance);

/// <summary>
/// Cari ekstre (01-PROJE-TANIMI.md §8): devir satırı + yıl hareketleri + yürüyen bakiye + toplamlar.
/// Toplamlar devir satırını içerir; <c>ClosingBalance = TotalDebit − TotalCredit</c>.
/// </summary>
public sealed record StatementDto(
    StatementCompanyDto Company,
    StatementCariDto Cari,
    int Year,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    decimal OpeningBalance,
    IReadOnlyList<StatementRowDto> Rows,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal ClosingBalance);

/// <summary>İndirilecek dosya (akış çağıran tarafından kapatılır).</summary>
public sealed record FileContent(Stream Content, string FileName, string ContentType);
