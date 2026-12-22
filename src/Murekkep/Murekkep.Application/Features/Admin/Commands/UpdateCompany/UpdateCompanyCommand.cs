using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Admin.Models;
using Murekkep.Application.Features.Admin.Queries.GetCompanyById;
using Murekkep.Application.Features.Admin.Rules;
using Murekkep.Application.Features.Companies.Models;
using Murekkep.Application.Features.Companies.Rules;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Admin.Commands.UpdateCompany;

public sealed record UpdateCompanyCommand(
    Guid Id,
    string Title,
    string TaxNumber,
    string? TaxOffice,
    string? Address,
    string? City,
    string? District,
    string? Phone,
    string? Email) : IRequest<AdminCompanyDto>, ICompanyInfo
{
    internal sealed class Handler(ICompanyRepository companies, AdminBusinessRules rules, ISender sender)
        : IRequestHandler<UpdateCompanyCommand, AdminCompanyDto>
    {
        public async Task<AdminCompanyDto> Handle(UpdateCompanyCommand request, CancellationToken cancellationToken)
        {
            var company = await rules.GetCompanyAsync(request.Id, tracking: true, cancellationToken);
            CompanyInfoValidator.Apply(request, company);
            await companies.UpdateAsync(company, cancellationToken);
            return await sender.Send(new GetCompanyByIdQuery(company.Id), cancellationToken);
        }
    }
}

public sealed class UpdateCompanyCommandValidator : AbstractValidator<UpdateCompanyCommand>
{
    public UpdateCompanyCommandValidator() => Include(new CompanyInfoValidator());
}
