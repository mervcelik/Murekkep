using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Companies.Commands.DeleteCompanyLogo;

/// <summary>Şirket logosunu kaldırır; ekstre başlığı yalnız şirket bilgileriyle üretilir.</summary>
public sealed record DeleteCompanyLogoCommand : IRequest
{
    internal sealed class Handler(
        ICompanyRepository companies,
        IStoredFileRepository files,
        IFileStorage storage,
        ICurrentUser currentUser) : IRequestHandler<DeleteCompanyLogoCommand>
    {
        public async Task Handle(DeleteCompanyLogoCommand request, CancellationToken cancellationToken)
        {
            var companyId = currentUser.CompanyId ?? throw new AuthorizationException("Bu işlem sadece şirket kullanıcıları içindir.");
            var company = await companies.GetAsync(c => c.Id == companyId, enableTracking: true, cancellationToken: cancellationToken)
                ?? throw new NotFoundException("Şirket bulunamadı.");
            if (company.LogoFileId is not { } fileId) return;

            company.LogoFileId = null;
            await companies.UpdateAsync(company, cancellationToken);
            if (await files.GetAsync(f => f.Id == fileId, enableTracking: true, cancellationToken: cancellationToken) is { } file)
            {
                await files.DeleteAsync(file, permanent: true, cancellationToken);
                await storage.DeleteAsync(file.Path, cancellationToken);
            }
        }
    }
}
