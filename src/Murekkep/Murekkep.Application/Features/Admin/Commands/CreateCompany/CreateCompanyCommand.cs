using AutoMapper;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Admin.Models;
using Murekkep.Application.Features.Companies.Models;
using Murekkep.Application.Features.Companies.Rules;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Admin.Commands.CreateCompany;

public sealed record CreateCompanyCommand(
    string Title,
    string TaxNumber,
    string? TaxOffice,
    string? Address,
    string? City,
    string? District,
    string? Phone,
    string? Email) : IRequest<AdminCompanyDto>, ICompanyInfo
{
    internal sealed class Handler(ICompanyRepository companies, IMapper mapper) : IRequestHandler<CreateCompanyCommand, AdminCompanyDto>
    {
        public async Task<AdminCompanyDto> Handle(CreateCompanyCommand request, CancellationToken cancellationToken)
        {
            var company = new Company { Id = Guid.CreateVersion7(), IsActive = true };
            CompanyInfoValidator.Apply(request, company);
            await companies.AddAsync(company, cancellationToken);
            return mapper.Map<AdminCompanyDto>(company);
        }
    }
}

public sealed class CreateCompanyCommandValidator : AbstractValidator<CreateCompanyCommand>
{
    public CreateCompanyCommandValidator() => Include(new CompanyInfoValidator());
}
