using AutoMapper;
using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Murekkep.Application.Features.Companies.Constants;
using Murekkep.Application.Features.Companies.Models;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Files;

namespace Murekkep.Application.Features.Companies.Commands.UploadCompanyLogo;

/// <summary>
/// Şirket logosunu yükler veya değiştirir (K-068). PNG veya JPG, en fazla 1 MB; içerik imzasıyla doğrulanır, uzantıya
/// güvenilmez. Kalıcı dosyadır; değiştirilen eski logo silinir.
/// </summary>
public sealed record UploadCompanyLogoCommand(string FileName, long Length, Stream Content) : IRequest<CompanyDto>
{
    public const long MaxSize = 1024 * 1024;
    private const int PayloadTooLargeStatus = 413;
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

    internal sealed class Handler(
        ICompanyRepository companies,
        IStoredFileRepository files,
        IFileStorage storage,
        ICurrentUser currentUser,
        IMapper mapper) : IRequestHandler<UploadCompanyLogoCommand, CompanyDto>
    {
        public async Task<CompanyDto> Handle(UploadCompanyLogoCommand request, CancellationToken cancellationToken)
        {
            var companyId = currentUser.CompanyId ?? throw new AuthorizationException("Bu işlem sadece şirket kullanıcıları içindir.");
            var company = await companies.GetAsync(c => c.Id == companyId, enableTracking: true, cancellationToken: cancellationToken)
                ?? throw new NotFoundException("Şirket bulunamadı.");

            if (request.Length > MaxSize) throw TooLarge();
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await request.Content.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > MaxSize) throw TooLarge();
                await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            }

            var (extension, contentType) = Detect(buffer)
                ?? throw new BusinessException(CompanyErrors.InvalidLogo, "Logo PNG veya JPG olmalı.");

            var path = $"{companyId}/sirket/logo-{Guid.NewGuid():N}{extension}";
            buffer.Position = 0;
            await storage.SaveAsync(path, buffer, cancellationToken);

            var previousId = company.LogoFileId;
            try
            {
                var stored = await files.AddAsync(new StoredFile
                {
                    Id = Guid.CreateVersion7(),
                    Kind = StoredFileKind.CompanyLogo,
                    Path = path,
                    FileName = FileNames.SanitizeUploaded(request.FileName, "logo" + extension),
                    ContentType = contentType,
                    Size = buffer.Length,
                    ExpiresAt = FileRetention.ExpiresAt(StoredFileKind.CompanyLogo, DateTime.UtcNow),
                }, cancellationToken);
                company.LogoFileId = stored.Id;
                await companies.UpdateAsync(company, cancellationToken);
            }
            catch
            {
                await storage.DeleteAsync(path, CancellationToken.None);
                throw;
            }

            if (previousId is { } oldId
                && await files.GetAsync(f => f.Id == oldId, enableTracking: true, cancellationToken: cancellationToken) is { } old)
            {
                await files.DeleteAsync(old, permanent: true, cancellationToken);
                await storage.DeleteAsync(old.Path, cancellationToken);
            }

            return mapper.Map<CompanyDto>(company);
        }

        private static BusinessException TooLarge() =>
            new(CompanyErrors.LogoTooLarge, "Logo 1 MB'tan büyük olamaz.", PayloadTooLargeStatus);

        private static (string Extension, string ContentType)? Detect(MemoryStream buffer)
        {
            var bytes = buffer.GetBuffer().AsSpan(0, (int)buffer.Length);
            if (bytes.StartsWith(PngSignature)) return (".png", "image/png");
            if (bytes.StartsWith(JpegSignature)) return (".jpg", "image/jpeg");
            return null;
        }
    }
}
