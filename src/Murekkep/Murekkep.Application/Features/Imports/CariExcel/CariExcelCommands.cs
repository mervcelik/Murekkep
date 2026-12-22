using Core.Application.Pipelines.Transaction;
using Core.CrossCuttingConcerns.Exceptions;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Domain.Files;

namespace Murekkep.Application.Features.Imports.CariExcel;

/// <summary>Boş cari aktarım şablonu (.xlsx).</summary>
public sealed record GetCariExcelTemplateQuery : IRequest<FileContent>
{
    public const string FileName = "Cari-Aktarim-Sablonu.xlsx";

    internal sealed class Handler(ICariExcelFile excel) : IRequestHandler<GetCariExcelTemplateQuery, FileContent>
    {
        public Task<FileContent> Handle(GetCariExcelTemplateQuery request, CancellationToken cancellationToken) =>
            Task.FromResult(new FileContent(new MemoryStream(excel.CreateTemplate()), FileName, IExcelReportWriter.ContentType));
    }
}

/// <summary>
/// Excel'i okur ve satırları hatalarıyla döner; <b>hiçbir cari kaydetmez</b> (01-PROJE-TANIMI.md §10.2).
/// Yüklenen dosya 30 gün saklanır (K-021).
/// </summary>
public sealed record PreviewCariExcelCommand(string FileName, long Length, Stream Content) : IRequest<CariExcelPreviewDto>
{
    internal sealed class Handler(
        ICariExcelFile excel,
        CariImportValidator validator,
        ICurrentUser currentUser,
        IStoredFileRepository files,
        IFileStorage storage,
        TimeProvider time) : IRequestHandler<PreviewCariExcelCommand, CariExcelPreviewDto>
    {
        public async Task<CariExcelPreviewDto> Handle(PreviewCariExcelCommand request, CancellationToken cancellationToken)
        {
            var fileName = FileNames.SanitizeUploaded(request.FileName, "cariler.xlsx");
            if (!fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                throw new BusinessException(ImportErrors.ExcelInvalid, "Sadece .xlsx uzantılı Excel dosyası yüklenebilir.");

            using var buffer = await ImportFiles.ReadWithLimitAsync(request.Content, request.Length, CariExcelColumns.MaxFileSize,
                ImportErrors.ExcelTooLarge, "Excel dosyası 5 MB'tan büyük olamaz.", cancellationToken);
            var rows = excel.Read(buffer);
            var errors = await validator.ValidateAsync(rows.Select(r => r.Values).ToList(), cancellationToken);

            var companyId = currentUser.CompanyId ?? throw new AuthorizationException("Şirket bilgisi bulunamadı.");
            var now = time.GetUtcNow().UtcDateTime;
            var path = $"{companyId}/{now.Year}/import-excel/{Guid.NewGuid():N}.xlsx";
            buffer.Position = 0;
            await storage.SaveAsync(path, buffer, cancellationToken);
            StoredFile stored;
            try
            {
                stored = await files.AddAsync(new StoredFile
                {
                    Id = Guid.CreateVersion7(),
                    Kind = StoredFileKind.ImportExcel,
                    Path = path,
                    FileName = fileName,
                    ContentType = IExcelReportWriter.ContentType,
                    Size = buffer.Length,
                    ExpiresAt = FileRetention.ExpiresAt(StoredFileKind.ImportExcel, now),
                }, cancellationToken);
            }
            catch
            {
                await storage.DeleteAsync(path, CancellationToken.None);
                throw;
            }

            var dtos = rows.Select((r, i) => new CariImportRowDto(r.RowNo, r.Values, errors[i])).ToList();
            return new CariExcelPreviewDto(stored.Id, fileName, CariExcelColumns.MaxRows, dtos.Count(d => d.Errors.Count > 0), dtos);
        }
    }
}

/// <summary>
/// Onaylanan listeyi kaydeder. Sunucu tüm satırları yeniden doğrular; tek satır geçersizse <b>hiçbiri</b> kaydedilmez
/// (K-076). Hatalar <c>rows[i].alan</c> anahtarlarıyla döner.
/// </summary>
public sealed record CommitCariImportCommand(IReadOnlyList<CariInputModel> Rows) : IRequest<CariImportResultDto>, ITransactionalRequest
{
    internal sealed class Handler(ICariRepository cariler, CariImportValidator validator)
        : IRequestHandler<CommitCariImportCommand, CariImportResultDto>
    {
        public async Task<CariImportResultDto> Handle(CommitCariImportCommand request, CancellationToken cancellationToken)
        {
            var errors = await validator.ValidateAsync(request.Rows, cancellationToken);
            var failures = errors
                .SelectMany((list, i) => list.Select(e => (Key: $"rows[{i}].{e.Field}", e.Message)))
                .GroupBy(e => e.Key, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Message).Distinct().ToArray(), StringComparer.Ordinal);
            if (failures.Count > 0) throw new Core.CrossCuttingConcerns.Exceptions.ValidationException(failures);

            var entities = request.Rows.Select(row =>
            {
                var cari = new Cari { Id = Guid.CreateVersion7(), IsActive = true };
                CariInfoValidator.Apply(row, cari);
                return cari;
            }).ToList();
            await cariler.AddRangeAsync(entities, cancellationToken);
            return new CariImportResultDto(entities.Count);
        }
    }
}

public sealed class CommitCariImportCommandValidator : AbstractValidator<CommitCariImportCommand>
{
    public CommitCariImportCommandValidator()
    {
        RuleFor(x => x.Rows)
            .NotEmpty().WithMessage("Kaydedilecek cari yok.")
            .Must(r => r.Count <= CariExcelColumns.MaxRows).WithMessage($"Tek seferde en fazla {CariExcelColumns.MaxRows} cari aktarılabilir.");
        RuleForEach(x => x.Rows).NotNull().WithMessage("Satır boş olamaz.");
    }
}
