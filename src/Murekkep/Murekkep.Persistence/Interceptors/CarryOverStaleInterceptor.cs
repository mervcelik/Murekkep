using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Murekkep.Domain.CarryOvers;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Persistence.Interceptors;

/// <summary>
/// <c>TransactionChangedEvent</c> (02-MIMARI.md §7): bir hareket eklenir, değişir veya silinirse (fatura, tahsilat,
/// elle devir…) hareketin eski ve yeni tarihinden sonraki yılların <b>hesaplanan</b> devirleri ve o yılların devir
/// kayıtları aynı kayıt işleminde "güncel değil" olur (K-065). Elle girilen devirler işaretlenmez.
/// </summary>
public sealed class CarryOverStaleInterceptor : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context) await MarkAsync(context, cancellationToken);
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is { } context) MarkAsync(context, CancellationToken.None).GetAwaiter().GetResult();
        return base.SavingChanges(eventData, result);
    }

    private static async Task MarkAsync(DbContext context, CancellationToken cancellationToken)
    {
        // Etkilenen (cari, en erken hareket tarihi). Silinen ve taşınan hareketler için eski değerler de sayılır.
        var earliest = new Dictionary<Guid, DateOnly>();
        foreach (var entry in context.ChangeTracker.Entries<CariTransaction>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    Add(earliest, entry.Entity.CariId, entry.Entity.Date);
                    break;
                case EntityState.Deleted:
                    Add(earliest, Original<Guid>(entry, nameof(CariTransaction.CariId)), Original<DateOnly>(entry, nameof(CariTransaction.Date)));
                    break;
                case EntityState.Modified when AffectsBalance(entry):
                    Add(earliest, Original<Guid>(entry, nameof(CariTransaction.CariId)), Original<DateOnly>(entry, nameof(CariTransaction.Date)));
                    Add(earliest, entry.Entity.CariId, entry.Entity.Date);
                    break;
            }
        }

        if (earliest.Count == 0) return;

        var cariIds = earliest.Keys.ToList();
        var minYear = earliest.Values.Min(d => d.Year);
        var carryOvers = await context.Set<CarryOver>()
            .Where(c => cariIds.Contains(c.CariId) && c.Year > minYear && c.Source == CarryOverSource.Calculated)
            .ToListAsync(cancellationToken);
        foreach (var c in carryOvers.Where(c => CarryOverRules.IsAffectedBy(c.Year, earliest[c.CariId])))
            c.IsStale = true;

        // Sıfır bakiyeli cariye devir kaydı yazılmaz (K-066); bu yüzden yılın devir kaydı da ayrıca işaretlenir.
        var runs = await context.Set<CarryOverRun>().Where(r => r.Year > minYear).ToListAsync(cancellationToken);
        foreach (var run in runs.Where(r => earliest.Values.Any(d => CarryOverRules.IsAffectedBy(r.Year, d))))
            run.IsStale = true;
    }

    private static bool AffectsBalance(EntityEntry<CariTransaction> entry) =>
        new[] { nameof(CariTransaction.Date), nameof(CariTransaction.CariId), nameof(CariTransaction.AmountTry),
                nameof(CariTransaction.DebitCredit), nameof(CariTransaction.DeletedAt) }
            .Any(name => entry.Property(name).IsModified);

    private static T Original<T>(EntityEntry<CariTransaction> entry, string property) =>
        (T)entry.Property(property).OriginalValue!;

    private static void Add(Dictionary<Guid, DateOnly> map, Guid cariId, DateOnly date)
    {
        if (!map.TryGetValue(cariId, out var current) || date < current) map[cariId] = date;
    }
}
