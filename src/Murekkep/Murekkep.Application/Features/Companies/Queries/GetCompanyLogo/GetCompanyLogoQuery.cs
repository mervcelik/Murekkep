using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Murekkep.Application.Features.Companies.Constants;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Companies.Queries.GetCompanyLogo;

/// <summary>Oturumdaki şirketin logosu (önizleme için). Logo yoksa 404 <c>LOGO_NOT_FOUND</c>.</summary>
public sealed record GetCompanyLogoQuery : IRequest<FileContent>
{
    internal sealed class Handler(
        ICompanyRepository companies,
        IStoredFileRepository files,
        IFileStorage storage,
        ICurrentUser currentUser) : IRequestHandler<GetCompanyLogoQuery, FileContent>
    {
        public async Task<FileContent> Handle(GetCompanyLogoQuery request, CancellationToken cancellationToken)
        {
            var companyId = currentUser.CompanyId ?? throw new AuthorizationException("Bu işlem sadece şirket kullanıcıları içindir.");
            var company = await companies.GetAsync(c => c.Id == companyId, enableTracking: false, cancellationToken: cancellationToken)
                ?? throw new NotFoundException("Şirket bulunamadı.");
            var file = company.LogoFileId is { } fileId
                ? await files.GetAsync(f => f.Id == fileId, enableTracking: false, cancellationToken: cancellationToken)
                : null;
            if (file is null) throw new NotFoundException("Şirket logosu yok.", CompanyErrors.LogoNotFound);
            try
            {
                return new FileContent(await storage.OpenReadAsync(file.Path, cancellationToken), file.FileName, file.ContentType);
            }
            catch (FileNotFoundException)
            {
                throw new NotFoundException("Şirket logosu yok.", CompanyErrors.LogoNotFound);
            }
        }
    }
}
