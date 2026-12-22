using System.IO.Compression;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Murekkep.Application.Features.Exports.Constants;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Features.Statements.Services;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.ReadServices;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Files;

namespace Murekkep.Application.Features.Exports.Commands.BuildStatementsZip;

/// <summary>
/// Toplu ekstre ZIP'ini üretir (arka plan işi çalıştırır; kiracı işi başlatan şirkettir). Kapsam K-069: yıl içinde
/// hareketi olan veya yıla devreden cariler. İlerleme <c>Processed/Total</c> ile güncellenir. ZIP 7 gün saklanır (K-021).
/// Hata olursa iş <c>Failed</c> olur; ayrıntı loga yazılır, kullanıcıya genel mesaj döner.
/// </summary>
public sealed record BuildStatementsZipCommand(Guid ExportJobId) : IRequest
{
    private const int ProgressSaveInterval = 10;

    internal sealed class Handler(
        IExportJobRepository jobs,
        IStoredFileRepository files,
        IStatementReadService reads,
        IFileStorage storage,
        StatementService statements,
        TimeProvider timeProvider,
        ILogger<BuildStatementsZipCommand> logger) : IRequestHandler<BuildStatementsZipCommand>
    {
        public async Task Handle(BuildStatementsZipCommand request, CancellationToken cancellationToken)
        {
            var job = await jobs.Query().AsTracking().FirstOrDefaultAsync(j => j.Id == request.ExportJobId, cancellationToken);
            if (job is null || job.Status is ExportJobStatus.Completed or ExportJobStatus.Failed) return;

            job.Status = ExportJobStatus.Running;
            job.StartedAt = timeProvider.GetUtcNow().UtcDateTime;
            job.Processed = 0;
            await jobs.SaveChangesAsync(cancellationToken);

            var tempPath = Path.Combine(Path.GetTempPath(), $"murekkep-zip-{job.Id:N}.zip");
            try
            {
                var company = await statements.GetCompanyAsync(cancellationToken);
                var cariIds = await reads.GetCariIdsWithActivityAsync(job.Year, cancellationToken);
                job.Total = cariIds.Count;
                await jobs.SaveChangesAsync(cancellationToken);

                if (cariIds.Count > 0)
                {
                    var logo = await statements.LoadLogoAsync(company, cancellationToken);
                    await using (var zipFile = new FileStream(tempPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                    using (var zip = new ZipArchive(zipFile, ZipArchiveMode.Create, leaveOpen: false))
                    {
                        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var cariId in cariIds)
                        {
                            var statement = await statements.BuildAsync(company, cariId, job.Year, cancellationToken);
                            var pdf = statements.RenderPdf(statement, logo);
                            var entry = zip.CreateEntry(UniqueName(StatementBuilder.FileStem(statement.Cari.Title, job.Year), usedNames),
                                CompressionLevel.Optimal);
                            await using (var entryStream = await entry.OpenAsync(cancellationToken))
                                await entryStream.WriteAsync(pdf, cancellationToken);

                            job.Processed++;
                            if (job.Processed % ProgressSaveInterval == 0) await jobs.SaveChangesAsync(cancellationToken);
                        }
                    }

                    var now = timeProvider.GetUtcNow().UtcDateTime;
                    var path = $"{company.Id}/{job.Year}/zip/{Guid.NewGuid():N}.zip";
                    long size;
                    await using (var zipRead = new FileStream(tempPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        size = zipRead.Length;
                        await storage.SaveAsync(path, zipRead, cancellationToken);
                    }

                    var stored = await files.AddAsync(new StoredFile
                    {
                        Id = Guid.CreateVersion7(),
                        Kind = StoredFileKind.Zip,
                        Path = path,
                        FileName = $"Ekstreler-{job.Year}-{FileNames.Slug(company.Title, "sirket")}.zip",
                        ContentType = "application/zip",
                        Size = size,
                        ExpiresAt = FileRetention.ExpiresAt(StoredFileKind.Zip, now),
                    }, cancellationToken);
                    job.FileId = stored.Id;
                }

                job.Status = ExportJobStatus.Completed;
                job.CompletedAt = timeProvider.GetUtcNow().UtcDateTime;
                await jobs.SaveChangesAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Toplu ekstre ZIP'i hazırlanamadı: {ExportJobId}", job.Id);
                job.Status = ExportJobStatus.Failed;
                job.Error = ExportErrors.FailedMessage;
                job.CompletedAt = timeProvider.GetUtcNow().UtcDateTime;
                await jobs.SaveChangesAsync(CancellationToken.None);
            }
            finally
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }

        /// <summary>Aynı ünvanlı (ör. şube) carilerin dosyaları çakışmasın: "-2", "-3" eklenir.</summary>
        private static string UniqueName(string stem, HashSet<string> used)
        {
            var name = $"{stem}.pdf";
            for (var i = 2; !used.Add(name); i++) name = $"{stem}-{i}.pdf";
            return name;
        }
    }
}
