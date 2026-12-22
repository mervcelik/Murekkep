using Core.Application.Rules;
using Core.CrossCuttingConcerns.Exceptions;
using Murekkep.Application.Features.Cariler.Constants;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Cariler.Rules;

/// <summary>
/// Cari iş kuralları. Sorgular kiracı filtresinden geçer: başka şirketin carisi "bulunamadı" (404) olur.
/// </summary>
public sealed class CariBusinessRules(ICariRepository cariler, ICariTransactionRepository transactions) : BaseBusinessRules
{
    public const string NotFoundMessage = "Cari bulunamadı.";

    public async Task<Cari> GetAsync(Guid id, bool tracking, CancellationToken cancellationToken) =>
        EnsureExists(await cariler.GetAsync(c => c.Id == id, enableTracking: tracking, cancellationToken: cancellationToken),
            NotFoundMessage);

    /// <summary>K-055: aynı şirkette aynı vergi numarasıyla ikinci cari olamaz (pasifler dahil).</summary>
    public async Task EnsureTaxNumberUniqueAsync(string taxNumber, Guid? exceptId, CancellationToken cancellationToken)
    {
        var normalized = taxNumber.Trim();
        if (await cariler.AnyAsync(c => c.TaxNumber == normalized && c.Id != exceptId, cancellationToken: cancellationToken))
            throw new ConflictException(CariErrors.TaxNumberExists, "Bu vergi numarasıyla kayıtlı bir cari zaten var.");
    }

    /// <summary>
    /// Silme ön koşulu: carinin hareketi (fatura, tahsilat, ödeme, devir) olmamalı; varsa
    /// <c>CARI_HAS_TRANSACTIONS</c> ile reddedilir — böyle cari pasifleştirilir (01-PROJE-TANIMI.md §4).
    /// </summary>
    public async Task EnsureCanBeDeletedAsync(Cari cari, CancellationToken cancellationToken)
    {
        if (await transactions.AnyAsync(t => t.CariId == cari.Id, cancellationToken: cancellationToken))
            throw new ConflictException(CariErrors.HasTransactions, "Hareketi olan cari silinemez; pasifleştirebilirsiniz.");
    }
}
