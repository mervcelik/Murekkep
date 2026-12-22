using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Files.Queries.GetStoredFile;

/// <summary>
/// Depodaki dosyayı indirir (02-MIMARI.md §8): dosyalar statik yayınlanmaz, sadece bu yetkili uçtan. Kiracı filtresi
/// nedeniyle başka şirketin dosyası 404; süresi dolmuş dosya da 404.
/// </summary>
public sealed record GetStoredFileQuery(Guid Id) : IRequest<FileContent>
{
    public const string NotFoundMessage = "Dosya bulunamadı veya süresi doldu.";

    internal sealed class Handler(IStoredFileRepository files, IFileStorage storage, TimeProvider timeProvider)
        : IRequestHandler<GetStoredFileQuery, FileContent>
    {
        public async Task<FileContent> Handle(GetStoredFileQuery request, CancellationToken cancellationToken)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var file = await files.Query().AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == request.Id && (f.ExpiresAt == null || f.ExpiresAt > now), cancellationToken)
                ?? throw new NotFoundException(NotFoundMessage);
            try
            {
                return new FileContent(await storage.OpenReadAsync(file.Path, cancellationToken), file.FileName, file.ContentType);
            }
            catch (FileNotFoundException)
            {
                throw new NotFoundException(NotFoundMessage);
            }
        }
    }
}
