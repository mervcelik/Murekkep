namespace Murekkep.Application.Services.Abstractions;

/// <summary>
/// Arka plan işi kuyruğu (Infrastructure: Hangfire). İş kullanıcısız çalışır; kiracı açıkça verilir ve iş içinde
/// <see cref="ICurrentUser.CompanyId"/> olarak görünür.
/// </summary>
public interface IBackgroundJobs
{
    Task EnqueueStatementsZipAsync(Guid exportJobId, Guid companyId, CancellationToken cancellationToken = default);

    /// <summary>Kuyruktaki maili gönderir; geçici hatada en fazla 3 deneme, artan beklemeyle.</summary>
    Task EnqueueMailAsync(Guid mailLogId, Guid companyId, CancellationToken cancellationToken = default);
}
