using Hangfire;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Murekkep.Application.Features.Exports.Commands.BuildStatementsZip;
using Murekkep.Application.Features.Files.Commands.CleanupExpiredFiles;
using Murekkep.Application.Features.Mail.Commands.DeliverMail;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Infrastructure.Security;

namespace Murekkep.Infrastructure.Jobs;

public sealed class BackgroundJobOptions
{
    public const string SectionName = "BackgroundJobs";

    /// <summary>
    /// <c>Hangfire</c> (varsayılan): işler MSSQL kuyruğundan Hangfire sunucusunda çalışır.
    /// <c>Inline</c>: iş aynı süreçte hemen çalışır (entegrasyon testleri); Hangfire kurulmaz, gece temizliği zamanlanmaz.
    /// </summary>
    public string Mode { get; set; } = HangfireMode;

    public const string HangfireMode = "Hangfire";
    public const string InlineMode = "Inline";

    /// <summary>Gece temizliğinin zamanı (cron, Europe/Istanbul).</summary>
    public string CleanupCron { get; set; } = "0 3 * * *";
}

/// <summary>Toplu ekstre işi. Kullanıcısız çalışır; kiracı iş parametresinden <see cref="JobTenantContext"/>'e verilir.</summary>
public sealed class StatementsZipJob(JobTenantContext tenant, ISender sender)
{
    [AutomaticRetry(Attempts = 0)]
    public async Task RunAsync(Guid exportJobId, Guid companyId, CancellationToken cancellationToken)
    {
        tenant.CompanyId = companyId;
        await sender.Send(new BuildStatementsZipCommand(exportJobId), cancellationToken);
    }
}

/// <summary>
/// Mail gönderimi. Geçici hatada (bağlantı, zaman aşımı) en fazla 3 deneme, artan beklemeyle (1 dk, 5 dk); deneme
/// sayısı ve hata gönderim kaydına yazılır.
/// </summary>
public sealed class SendMailJob(JobTenantContext tenant, ISender sender)
{
    [AutomaticRetry(Attempts = 2, DelaysInSeconds = [60, 300], OnAttemptsExceeded = AttemptsExceededAction.Delete)]
    public async Task RunAsync(Guid mailLogId, Guid companyId, CancellationToken cancellationToken)
    {
        if (await RunOnceAsync(mailLogId, companyId, cancellationToken))
            throw new MailRetryException(mailLogId);
    }

    /// <summary>Bir deneme; <c>true</c> = tekrar denenmeli.</summary>
    public Task<bool> RunOnceAsync(Guid mailLogId, Guid companyId, CancellationToken cancellationToken)
    {
        tenant.CompanyId = companyId;
        return sender.Send(new DeliverMailCommand(mailLogId), cancellationToken);
    }
}

/// <summary>Hangfire'ın işi tekrar denemesi için fırlatılır; hata ayrıntısı gönderim kaydındadır.</summary>
public sealed class MailRetryException(Guid mailLogId)
    : Exception($"Mail gönderimi tekrar denenecek: {mailLogId}");

/// <summary>Gece temizliği (K-021): süresi dolan dosyalar. Tüm şirketlerin dosyalarına bakar.</summary>
public sealed class CleanupExpiredFilesJob(ISender sender)
{
    public const string RecurringId = "dosya-temizligi";

    [AutomaticRetry(Attempts = 2)]
    public Task RunAsync(CancellationToken cancellationToken) => sender.Send(new CleanupExpiredFilesCommand(), cancellationToken);
}

public sealed class HangfireBackgroundJobs(IBackgroundJobClient client) : IBackgroundJobs
{
    public Task EnqueueStatementsZipAsync(Guid exportJobId, Guid companyId, CancellationToken cancellationToken = default)
    {
        client.Enqueue<StatementsZipJob>(j => j.RunAsync(exportJobId, companyId, CancellationToken.None));
        return Task.CompletedTask;
    }

    public Task EnqueueMailAsync(Guid mailLogId, Guid companyId, CancellationToken cancellationToken = default)
    {
        client.Enqueue<SendMailJob>(j => j.RunAsync(mailLogId, companyId, CancellationToken.None));
        return Task.CompletedTask;
    }
}

/// <summary>Testler için: işi ayrı bir DI kapsamında hemen çalıştırır (Hangfire'ın iş başına kapsam açması gibi).</summary>
public sealed class InlineBackgroundJobs(IServiceScopeFactory scopeFactory) : IBackgroundJobs
{
    public async Task EnqueueStatementsZipAsync(Guid exportJobId, Guid companyId, CancellationToken cancellationToken = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<StatementsZipJob>().RunAsync(exportJobId, companyId, cancellationToken);
    }

    /// <summary>Denemeler beklemeden art arda yapılır (en fazla 3).</summary>
    public async Task EnqueueMailAsync(Guid mailLogId, Guid companyId, CancellationToken cancellationToken = default)
    {
        for (var attempt = 0; attempt < Domain.Entities.MailLog.MaxAttempts; attempt++)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            if (!await scope.ServiceProvider.GetRequiredService<SendMailJob>().RunOnceAsync(mailLogId, companyId, cancellationToken))
                return;
        }
    }
}
