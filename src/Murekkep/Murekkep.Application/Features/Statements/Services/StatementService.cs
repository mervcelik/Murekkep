using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.Extensions.Logging;
using Murekkep.Application.Common;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.ReadServices;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.CarryOvers;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Statements.Services;

/// <summary>Ekstre üretimi: tekli PDF/JSON ve toplu ZIP ortak kullanır. Kiracı <see cref="ICurrentUser.CompanyId"/>'dir.</summary>
public sealed class StatementService(
    ICompanyRepository companies,
    ICariRepository cariler,
    IStoredFileRepository files,
    IStatementReadService reads,
    IFileStorage storage,
    IStatementPdfRenderer renderer,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<StatementService> logger)
{
    public const string PdfContentType = "application/pdf";

    /// <summary>Ekstre yılı aralığı: devirle aynı (2000 – gelecek yıl).</summary>
    public int MaxYear => BusinessCalendar.Today(timeProvider).Year + 1;

    public static int MinYear => CarryOverRules.MinYear;

    public async Task<Company> GetCompanyAsync(CancellationToken cancellationToken)
    {
        var companyId = currentUser.CompanyId
            ?? throw new AuthorizationException("Bu işlem sadece şirket kullanıcıları içindir.", "TENANT_REQUIRED");
        return await companies.GetAsync(c => c.Id == companyId, enableTracking: false, cancellationToken: cancellationToken)
            ?? throw new NotFoundException("Şirket bulunamadı.");
    }

    public async Task<StatementDto> BuildAsync(Company company, Guid cariId, int year, CancellationToken cancellationToken)
    {
        var cari = await cariler.GetAsync(c => c.Id == cariId, enableTracking: false, cancellationToken: cancellationToken)
            ?? throw new NotFoundException("Cari bulunamadı.");
        var source = await reads.GetSourceAsync(cariId, year, cancellationToken);
        return StatementBuilder.Build(
            new StatementCompanyDto(company.Title, company.TaxNumber, company.TaxOffice, company.Address, company.City,
                company.District, company.Phone, company.Email),
            new StatementCariDto(cari.Id, cari.Title, cari.TaxNumber, cari.TaxOffice, cari.Address, cari.City, cari.District),
            year,
            source);
    }

    /// <summary>Şirket logosu (K-068). Dosya diskte yoksa ekstre logosuz üretilir; hata vermez.</summary>
    public async Task<byte[]?> LoadLogoAsync(Company company, CancellationToken cancellationToken)
    {
        if (company.LogoFileId is not { } fileId) return null;
        var file = await files.GetAsync(f => f.Id == fileId, enableTracking: false, cancellationToken: cancellationToken);
        if (file is null) return null;
        try
        {
            await using var stream = await storage.OpenReadAsync(file.Path, cancellationToken);
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, cancellationToken);
            return buffer.ToArray();
        }
        catch (FileNotFoundException)
        {
            logger.LogWarning("Şirket logosu diskte yok: {FileId}", fileId);
            return null;
        }
    }

    public byte[] RenderPdf(StatementDto statement, byte[]? logo) =>
        renderer.Render(statement, logo, BusinessCalendar.Now(timeProvider));
}
