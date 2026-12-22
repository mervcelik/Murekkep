using MediatR;
using Microsoft.Extensions.Logging;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Files.Commands.CleanupExpiredFiles;

/// <summary>
/// Süresi dolmuş geçici dosyaları (ekstre, ZIP, içe aktarma) siler; gece job'ı çalıştırır (Hangfire zamanlaması Faz 6/10).
/// <c>ExpiresAt</c> boş olan kalıcı dosyalara — resmi fatura PDF'leri — asla dokunmaz. Sonuç: silinen dosya sayısı.
/// </summary>
public sealed record CleanupExpiredFilesCommand(int BatchSize = 500) : IRequest<int>
{
    internal sealed class Handler(
        IStoredFileRepository files,
        IFileStorage storage,
        TimeProvider timeProvider,
        ILogger<CleanupExpiredFilesCommand> logger) : IRequestHandler<CleanupExpiredFilesCommand, int>
    {
        public async Task<int> Handle(CleanupExpiredFilesCommand request, CancellationToken cancellationToken)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var total = 0;
            while (true)
            {
                var expired = await files.GetExpiredForCleanupAsync(now, request.BatchSize, cancellationToken);
                if (expired.Count == 0) break;

                foreach (var file in expired)
                {
                    try
                    {
                        await storage.DeleteAsync(file.Path, cancellationToken);
                    }
                    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                    {
                        // Disk silinemese de kayıt silinir; kalan dosya sonraki bakımda elle temizlenir.
                        logger.LogWarning(exception, "Süresi dolmuş dosya diskten silinemedi: {FileId}", file.Id);
                    }
                }

                total += await files.DeletePermanentlyForCleanupAsync(expired.Select(f => f.Id).ToList(), cancellationToken);
                if (expired.Count < request.BatchSize) break;
            }

            return total;
        }
    }
}
