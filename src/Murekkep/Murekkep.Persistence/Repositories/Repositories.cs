using Core.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Persistence.Contexts;
using Murekkep.Persistence.QueryFilters;

namespace Murekkep.Persistence.Repositories;

public sealed class CompanyRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<Company, Guid, AppDbContext>(context, timeProvider), ICompanyRepository;

public sealed class UserRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<User, Guid, AppDbContext>(context, timeProvider), IUserRepository;

public sealed class CariRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<Cari, Guid, AppDbContext>(context, timeProvider), ICariRepository;

public sealed class InvoiceRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<Invoice, Guid, AppDbContext>(context, timeProvider), IInvoiceRepository
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Context.SaveChangesAsync(cancellationToken);
}

public sealed class CariTransactionRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<CariTransaction, Guid, AppDbContext>(context, timeProvider), ICariTransactionRepository;

public sealed class CarryOverRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<CarryOver, Guid, AppDbContext>(context, timeProvider), ICarryOverRepository
{
    public void Track(CarryOver carryOver) => Context.CarryOvers.Add(carryOver);

    /// <summary>Devir kaydı kalıcı silinir (yeniden hesaplanabilir türetilmiş veri; benzersiz indeks sade kalır).</summary>
    public void Remove(CarryOver carryOver) => Context.CarryOvers.Remove(carryOver);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Context.SaveChangesAsync(cancellationToken);
}

public sealed class ExportJobRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<ExportJob, Guid, AppDbContext>(context, timeProvider), IExportJobRepository
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Context.SaveChangesAsync(cancellationToken);
}

public sealed class CarryOverRunRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<CarryOverRun, Guid, AppDbContext>(context, timeProvider), ICarryOverRunRepository;

public sealed class StoredFileRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<StoredFile, Guid, AppDbContext>(context, timeProvider), IStoredFileRepository
{
    public async Task<IReadOnlyList<StoredFile>> GetExpiredForCleanupAsync(DateTime utcNow, int take, CancellationToken cancellationToken = default) =>
        await Context.StoredFiles
            .IgnoreQueryFilters([TenantQueryFilter.Name])
            .AsNoTracking()
            .Where(f => f.ExpiresAt != null && f.ExpiresAt <= utcNow)
            .OrderBy(f => f.ExpiresAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> DeletePermanentlyForCleanupAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        Context.StoredFiles
            .IgnoreQueryFilters()
            .Where(f => ids.Contains(f.Id) && f.ExpiresAt != null)
            .ExecuteDeleteAsync(cancellationToken);
}

public sealed class RefreshTokenRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<RefreshToken, Guid, AppDbContext>(context, timeProvider), IRefreshTokenRepository
{
    public Task<int> RevokeAllForUserAsync(Guid userId, DateTime utcNow, string reason, CancellationToken cancellationToken = default) =>
        Context.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.RevokedAt, utcNow)
                .SetProperty(t => t.RevokedReason, reason)
                .SetProperty(t => t.UpdatedAt, utcNow), cancellationToken);

    public Task<int> RevokeFamilyAsync(Guid familyId, DateTime utcNow, string reason, CancellationToken cancellationToken = default) =>
        Context.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.RevokedAt, utcNow)
                .SetProperty(t => t.RevokedReason, reason)
                .SetProperty(t => t.UpdatedAt, utcNow), cancellationToken);

    public async Task<bool> TryMarkRotatedAsync(Guid tokenId, Guid replacedById, DateTime utcNow, CancellationToken cancellationToken = default) =>
        await Context.RefreshTokens
            .Where(t => t.Id == tokenId && t.RevokedAt == null && t.ReplacedById == null && t.ExpiresAt > utcNow)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.RevokedAt, utcNow)
                .SetProperty(t => t.RevokedReason, RefreshTokenRevokeReasons.Rotated)
                .SetProperty(t => t.ReplacedById, replacedById)
                .SetProperty(t => t.UpdatedAt, utcNow), cancellationToken) == 1;
}

public sealed class PasswordResetTokenRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<PasswordResetToken, Guid, AppDbContext>(context, timeProvider), IPasswordResetTokenRepository
{
    public Task<int> InvalidateAllForUserAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Context.PasswordResetTokens
            .Where(t => t.UserId == userId && t.UsedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.UsedAt, utcNow)
                .SetProperty(t => t.UpdatedAt, utcNow), cancellationToken);
}

public sealed class MailSettingsRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<MailSettings, Guid, AppDbContext>(context, timeProvider), IMailSettingsRepository;

public sealed class MailTemplateRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<MailTemplate, Guid, AppDbContext>(context, timeProvider), IMailTemplateRepository;

public sealed class MailLogRepository(AppDbContext context, TimeProvider timeProvider)
    : EfRepositoryBase<MailLog, Guid, AppDbContext>(context, timeProvider), IMailLogRepository;
