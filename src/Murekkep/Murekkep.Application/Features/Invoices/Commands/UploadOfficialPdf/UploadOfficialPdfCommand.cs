using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Murekkep.Application.Features.Invoices.Constants;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Files;

namespace Murekkep.Application.Features.Invoices.Commands.UploadOfficialPdf;

/// <summary>
/// Faturaya resmi PDF yükler veya mevcut olanı değiştirir (K-024). Kalıcı dosyadır (<c>ExpiresAt</c> boş).
/// Doğrulama: <c>.pdf</c> uzantısı, <c>%PDF-</c> imzası, en fazla 10 MB (aşarsa 413).
/// </summary>
public sealed record UploadOfficialPdfCommand(Guid InvoiceId, string FileName, long Length, Stream Content)
    : IRequest<OfficialPdfDto>
{
    public const long MaxSize = 10 * 1024 * 1024;
    public const string ContentType = "application/pdf";
    private const int PayloadTooLargeStatus = 413;
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    internal sealed class Handler(
        IInvoiceRepository invoices,
        IStoredFileRepository files,
        IFileStorage storage,
        InvoiceBusinessRules rules) : IRequestHandler<UploadOfficialPdfCommand, OfficialPdfDto>
    {
        public async Task<OfficialPdfDto> Handle(UploadOfficialPdfCommand request, CancellationToken cancellationToken)
        {
            var invoice = await rules.GetWithDetailsAsync(request.InvoiceId, tracking: true, cancellationToken);

            if (request.Length > MaxSize)
                throw new BusinessException(InvoiceErrors.PdfTooLarge, "Dosya 10 MB'tan büyük olamaz.", PayloadTooLargeStatus);

            var fileName = SanitizeFileName(request.FileName);
            if (!fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                throw new BusinessException(InvoiceErrors.InvalidPdf, "Sadece PDF dosyası yüklenebilir.");

            // Boyut sınırı aşıldıysa akış sınırda kesilir; bildirilen uzunluğa güvenilmez.
            using var buffer = new MemoryStream();
            await CopyWithLimitAsync(request.Content, buffer, MaxSize, cancellationToken);
            if (!HasPdfSignature(buffer))
                throw new BusinessException(InvoiceErrors.InvalidPdf, "Dosya geçerli bir PDF değil.");

            var path = $"{invoice.CompanyId}/{invoice.InvoiceDate.Year}/resmi-faturalar/{Guid.NewGuid():N}.pdf";
            buffer.Position = 0;
            await storage.SaveAsync(path, buffer, cancellationToken);

            var previous = invoice.OfficialPdfFile;
            StoredFile stored;
            try
            {
                stored = await files.AddAsync(new StoredFile
                {
                    Id = Guid.CreateVersion7(),
                    Kind = StoredFileKind.OfficialInvoicePdf,
                    Path = path,
                    FileName = fileName,
                    ContentType = ContentType,
                    Size = buffer.Length,
                    ExpiresAt = null,
                }, cancellationToken);

                invoice.OfficialPdfFileId = stored.Id;
                invoice.OfficialPdfFile = stored;
                await invoices.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                await storage.DeleteAsync(path, CancellationToken.None);
                throw;
            }

            // Değiştirilen eski dosya artık bağlı değil: kaydı ve diski temizlenir.
            if (previous is not null)
            {
                await files.DeleteAsync(previous, permanent: true, cancellationToken);
                await storage.DeleteAsync(previous.Path, cancellationToken);
            }

            return new OfficialPdfDto(stored.FileName, stored.Size, stored.CreatedAt);
        }

        private static async Task CopyWithLimitAsync(Stream source, Stream destination, long limit, CancellationToken cancellationToken)
        {
            var chunk = new byte[81920];
            long total = 0;
            int read;
            while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
            {
                total += read;
                if (total > limit)
                    throw new BusinessException(InvoiceErrors.PdfTooLarge, "Dosya 10 MB'tan büyük olamaz.", PayloadTooLargeStatus);
                await destination.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            }
        }

        private static bool HasPdfSignature(MemoryStream buffer) =>
            buffer.Length >= PdfSignature.Length && buffer.GetBuffer().AsSpan(0, PdfSignature.Length).SequenceEqual(PdfSignature);
    }

    /// <summary>Kullanıcının dosya adından sadece ad kısmı kalır; yol ve kontrol karakterleri atılır.</summary>
    public static string SanitizeFileName(string? fileName) => FileNames.SanitizeUploaded(fileName, "fatura.pdf");
}
