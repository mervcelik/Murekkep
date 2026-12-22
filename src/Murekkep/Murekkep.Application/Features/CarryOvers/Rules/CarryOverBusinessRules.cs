using Core.Application.Rules;
using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Common;
using Murekkep.Application.Features.CarryOvers.Constants;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.CarryOvers;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.CarryOvers.Rules;

/// <summary>
/// Devir kuralları (01-PROJE-TANIMI.md §7). Hesaplanan devir(Y) = Y'den önceki tüm hareketlerin (elle devir hareketleri
/// dahil) toplamıdır; önceki devire dayanmaz, bu yüzden zincirde her yıl bağımsız ve doğru hesaplanır.
/// </summary>
public sealed class CarryOverBusinessRules(
    ICarryOverRepository carryOvers,
    ICariTransactionRepository transactions,
    ICariRepository cariler,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : BaseBusinessRules
{
    /// <summary>Devir en erken 2000'e, en geç gelecek yıla yapılabilir (yıl sonundan önce erken devir).</summary>
    public int MaxYear => BusinessCalendar.Today(timeProvider).Year + 1;

    public Guid CompanyId => currentUser.CompanyId
        ?? throw new AuthorizationException("Devir sadece bir şirket adına yapılabilir.", "TENANT_REQUIRED");

    /// <summary>Cari başına Y'den önceki hareketlerin bakiyesi (Σ Borç − Σ Alacak); sıfır olanlar dahil değil.</summary>
    public async Task<Dictionary<Guid, decimal>> BalancesBeforeAsync(int year, Guid? cariId, CancellationToken cancellationToken)
    {
        var opening = CarryOverRules.OpeningDate(year);
        var query = transactions.Query().Where(t => t.Date < opening);
        if (cariId is { } id) query = query.Where(t => t.CariId == id);
        var rows = await query
            .GroupBy(t => t.CariId)
            .Select(g => new { CariId = g.Key, Balance = g.Sum(t => t.DebitCredit == DebitCredit.Debit ? t.AmountTry : -t.AmountTry) })
            .ToListAsync(cancellationToken);
        return rows.Where(r => r.Balance != 0).ToDictionary(r => r.CariId, r => r.Balance);
    }

    public async Task<Cari> EnsureCariExistsAsync(Guid cariId, CancellationToken cancellationToken) =>
        await cariler.GetAsync(c => c.Id == cariId, enableTracking: false, cancellationToken: cancellationToken)
        ?? throw new ValidationException("cariId", "Cari bulunamadı.");

    /// <summary>
    /// Elle devir sadece önceki yıl verisi yokken girilir: Y'den önce hareketi ya da daha eski bir devri olan cariye
    /// "Devir yap" kullanılır (01-PROJE-TANIMI.md §7).
    /// </summary>
    public async Task EnsureNoPriorDataAsync(Guid cariId, int year, CancellationToken cancellationToken)
    {
        var opening = CarryOverRules.OpeningDate(year);
        var hasPrior = await transactions.AnyAsync(t => t.CariId == cariId && t.Date < opening, cancellationToken: cancellationToken)
            || await carryOvers.AnyAsync(c => c.CariId == cariId && c.Year < year, cancellationToken: cancellationToken);
        if (hasPrior)
            throw new ConflictException(CarryOverErrors.HasPriorData,
                $"Bu carinin {year} öncesinde hareketi var; devri \"Devir yap\" ile hesaplayın.");
    }

    public async Task<CarryOver> GetManualAsync(Guid id, CancellationToken cancellationToken)
    {
        var carryOver = EnsureExists(
            await carryOvers.GetAsync(c => c.Id == id, enableTracking: true, cancellationToken: cancellationToken),
            CarryOverErrors.NotFoundMessage);
        if (carryOver.Source != CarryOverSource.Manual)
            throw new ConflictException(CarryOverErrors.NotManual, "Hesaplanan devir elle değiştirilemez; \"Yeniden hesapla\" kullanın.");
        return carryOver;
    }

    /// <summary>Elle devrin cari hareketini oluşturur/günceller (devir yılının ilk günü, tutar ve yön devirle aynı).</summary>
    public async Task SyncManualTransactionAsync(CarryOver carryOver, CancellationToken cancellationToken)
    {
        var existing = carryOver.TransactionId is { } txId
            ? await transactions.GetAsync(t => t.Id == txId, enableTracking: true, cancellationToken: cancellationToken)
            : null;
        var transaction = existing ?? new CariTransaction
        {
            Id = Guid.CreateVersion7(),
            Type = TransactionType.CarryOver,
            SourceType = TransactionSourceType.CarryOver,
            SourceId = carryOver.Id,
        };
        transaction.CariId = carryOver.CariId;
        transaction.Date = CarryOverRules.OpeningDate(carryOver.Year);
        transaction.Description = CarryOverErrors.Description;
        transaction.DebitCredit = carryOver.DebitCredit;
        transaction.Amount = carryOver.Amount;
        transaction.AmountTry = carryOver.AmountTry;

        if (existing is null) await transactions.AddAsync(transaction, cancellationToken);
        else await transactions.UpdateAsync(transaction, cancellationToken);
        carryOver.TransactionId = transaction.Id;
    }

    public async Task DeleteManualTransactionAsync(CarryOver carryOver, CancellationToken cancellationToken)
    {
        if (carryOver.TransactionId is not { } txId) return;
        if (await transactions.GetAsync(t => t.Id == txId, enableTracking: true, cancellationToken: cancellationToken) is { } tx)
            await transactions.DeleteAsync(tx, cancellationToken: cancellationToken);
        carryOver.TransactionId = null;
    }
}
