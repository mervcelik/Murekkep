using Core.Application.Rules;
using Core.CrossCuttingConcerns.Exceptions;
using Murekkep.Application.Features.CariTransactions.Constants;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.CariTransactions.Rules;

/// <summary>
/// Cari hareket iş kuralları. Sorgular kiracı filtresinden geçer: başka şirketin hareketi/carisi "bulunamadı" olur.
/// </summary>
public sealed class CariTransactionBusinessRules(ICariTransactionRepository transactions, ICariRepository cariler)
    : BaseBusinessRules
{
    public async Task<CariTransaction> GetAsync(Guid id, bool tracking, CancellationToken cancellationToken) =>
        EnsureExists(await transactions.GetAsync(t => t.Id == id, enableTracking: tracking, cancellationToken: cancellationToken),
            CariTransactionErrors.NotFoundMessage);

    /// <summary>Cari bu şirkette olmalı. Başka şirketin carisi alan hatası olarak döner (varlığı sızdırılmaz).</summary>
    public async Task<Cari> EnsureCariExistsAsync(Guid cariId, CancellationToken cancellationToken) =>
        await cariler.GetAsync(c => c.Id == cariId, enableTracking: false, cancellationToken: cancellationToken)
        ?? throw new ValidationException("cariId", "Cari bulunamadı.");

    public async Task<string> GetCariTitleAsync(Guid cariId, CancellationToken cancellationToken) =>
        (await cariler.GetAsync(c => c.Id == cariId, enableTracking: false, cancellationToken: cancellationToken))?.Title
        ?? string.Empty;

    /// <summary>Faturaya bağlı hareket sadece fatura üzerinden değişir (fatura düzenle/sil).</summary>
    public static void EnsureManual(CariTransaction transaction)
    {
        if (transaction.SourceType == TransactionSourceType.CarryOver)
            throw new ConflictException(CariTransactionErrors.ManagedByCarryOver,
                "Devir hareketi devir ekranından düzenlenir veya silinir.");
        if (transaction.SourceType != TransactionSourceType.Manual)
            throw new ConflictException(CariTransactionErrors.ManagedByInvoice,
                "Faturaya bağlı hareket fatura üzerinden düzenlenir veya silinir.");
    }
}
