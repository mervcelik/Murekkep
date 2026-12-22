using Core.Persistence.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Services.Repositories;

public interface ICompanyRepository : IAsyncRepository<Company, Guid>;

public interface IUserRepository : IAsyncRepository<User, Guid>;

public interface ICariRepository : IAsyncRepository<Cari, Guid>;

public interface IInvoiceRepository : IAsyncRepository<Invoice, Guid>
{
    /// <summary>Takip edilen (tracking) fatura grafiğindeki değişiklikleri kaydeder (kalem ekle/çıkar dahil).</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICariTransactionRepository : IAsyncRepository<CariTransaction, Guid>;

/// <summary>Devir kayıtları. Toplu hesaplamada değişiklikler biriktirilip tek seferde kaydedilir.</summary>
public interface ICarryOverRepository : IAsyncRepository<CarryOver, Guid>
{
    void Track(CarryOver carryOver);
    void Remove(CarryOver carryOver);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICarryOverRunRepository : IAsyncRepository<CarryOverRun, Guid>;

/// <summary>Dışa aktarma işleri. İlerleme takip edilen kayıt üzerinden ara ara kaydedilir.</summary>
public interface IExportJobRepository : IAsyncRepository<ExportJob, Guid>
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IStoredFileRepository : IAsyncRepository<StoredFile, Guid>
{
    /// <summary>
    /// Süresi dolmuş dosyalar, TÜM şirketlerde (kiracı filtresi kapalı — sadece temizlik işi kullanır).
    /// Kalıcı dosyalar (<c>ExpiresAt</c> boş, ör. resmi fatura PDF'i) asla dönmez.
    /// </summary>
    Task<IReadOnlyList<StoredFile>> GetExpiredForCleanupAsync(DateTime utcNow, int take, CancellationToken cancellationToken = default);

    /// <summary>Temizlik işi için kalıcı silme (kiracı filtresi kapalı).</summary>
    Task<int> DeletePermanentlyForCleanupAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
}

public interface IRefreshTokenRepository : IAsyncRepository<RefreshToken, Guid>
{
    /// <summary>Kullanıcının tüm aktif refresh token'larını iptal eder (şifre değişti, pasifleştirildi).</summary>
    Task<int> RevokeAllForUserAsync(Guid userId, DateTime utcNow, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Aktif token'ı atomik olarak "rotasyonla değiştirildi" diye işaretler. Token bu arada kullanılmış/iptal
    /// edilmişse false döner.
    /// </summary>
    Task<bool> TryMarkRotatedAsync(Guid tokenId, Guid replacedById, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Bir token ailesinin tamamını iptal eder (tekrar kullanım tespiti).</summary>
    Task<int> RevokeFamilyAsync(Guid familyId, DateTime utcNow, string reason, CancellationToken cancellationToken = default);
}

public interface IPasswordResetTokenRepository : IAsyncRepository<PasswordResetToken, Guid>
{
    /// <summary>Kullanıcının kullanılmamış tüm sıfırlama token'larını geçersiz kılar.</summary>
    Task<int> InvalidateAllForUserAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);
}

public interface IMailSettingsRepository : IAsyncRepository<MailSettings, Guid>;

public interface IMailTemplateRepository : IAsyncRepository<MailTemplate, Guid>;

public interface IMailLogRepository : IAsyncRepository<MailLog, Guid>;
