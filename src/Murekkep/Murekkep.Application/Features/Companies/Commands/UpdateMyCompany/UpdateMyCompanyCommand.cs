using AutoMapper;
using Core.CrossCuttingConcerns.Exceptions;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Companies.Models;
using Murekkep.Application.Features.Companies.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Companies.Commands.UpdateMyCompany;

/// <summary>Şirket kullanıcısı kendi şirketinin bilgilerini düzenler. Aktiflik durumu burada değişmez.</summary>
public sealed record UpdateMyCompanyCommand(
    string Title,
    string TaxNumber,
    string? TaxOffice,
    string? Address,
    string? City,
    string? District,
    string? Phone,
    string? Email) : IRequest<CompanyDto>, ICompanyInfo
{
    internal sealed class Handler(ICurrentUser currentUser, ICompanyRepository companies, IMapper mapper)
        : IRequestHandler<UpdateMyCompanyCommand, CompanyDto>
    {
        public async Task<CompanyDto> Handle(UpdateMyCompanyCommand request, CancellationToken cancellationToken)
        {
            var companyId = currentUser.CompanyId ?? throw new AuthorizationException("Bu işlem sadece şirket kullanıcıları içindir.");
            var company = await companies.GetAsync(c => c.Id == companyId, cancellationToken: cancellationToken)
                ?? throw new NotFoundException("Şirket bulunamadı.");

            CompanyInfoValidator.Apply(request, company);
            await companies.UpdateAsync(company, cancellationToken);
            return mapper.Map<CompanyDto>(company);
        }
    }
}

public sealed class UpdateMyCompanyCommandValidator : AbstractValidator<UpdateMyCompanyCommand>
{
    public UpdateMyCompanyCommandValidator() => Include(new CompanyInfoValidator());
}
