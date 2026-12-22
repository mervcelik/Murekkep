using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.CarryOvers.Models;

public sealed record CarryOverDto(
    Guid Id,
    Guid CariId,
    string CariTitle,
    int Year,
    decimal Amount,
    DebitCredit DebitCredit,
    CarryOverSource Source,
    bool IsStale,
    DateTime? CalculatedAt,
    DateTime? UpdatedAt)
{
    public static CarryOverDto From(CarryOver c, string cariTitle) => new(
        c.Id, c.CariId, cariTitle, c.Year, c.Amount, c.DebitCredit, c.Source, c.IsStale, c.CalculatedAt, c.UpdatedAt);
}

/// <summary>
/// Yılın devir durumu. <c>NeedsReminder</c>: devir yapılmamış ve önceki yılda hareket var (K-037).
/// <c>StaleYears</c>: devri "güncel değil" olan tüm yıllar (K-065), uyarı bandı için.
/// </summary>
public sealed record CarryOverStatusDto(
    int Year,
    bool IsDone,
    bool IsStale,
    DateTime? LastRunAt,
    bool NeedsReminder,
    int CarryOverCount,
    int ManualCount,
    int StaleCount,
    IReadOnlyList<int> StaleYears);

/// <summary>Elle girilmiş devir ile hesaplanan değer farklı; kullanıcı onayı olmadan ezilmedi.</summary>
public sealed record ManualCarryOverConflictDto(
    Guid CarryOverId,
    Guid CariId,
    string CariTitle,
    int Year,
    decimal ManualAmount,
    DebitCredit ManualDebitCredit,
    decimal CalculatedAmount,
    DebitCredit? CalculatedDebitCredit);

public sealed record RunCarryOverResultDto(
    int Year,
    IReadOnlyList<int> YearsProcessed,
    int Created,
    int Updated,
    int Removed,
    IReadOnlyList<ManualCarryOverConflictDto> ManualConflicts);
