using AutoMapper;
using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Murekkep.Application.Features.Companies.Models;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Companies.Queries.GetMyCompany;

/// <summary>Oturumdaki kullanıcının şirketi. Şirket kimliği token'daki <c>cid</c>'den gelir.</summary>
public sealed record GetMyCompanyQuery : IRequest<CompanyDto>
{
    internal sealed class Handler(ICurrentUser currentUser, ICompanyRepository companies, IMapper mapper)
        : IRequestHandler<GetMyCompanyQuery, CompanyDto>
    {
        public async Task<CompanyDto> Handle(GetMyCompanyQuery request, CancellationToken cancellationToken)
        {
            var companyId = currentUser.CompanyId ?? throw new AuthorizationException("Bu işlem sadece şirket kullanıcıları içindir.");
            var company = await companies.GetAsync(c => c.Id == companyId, enableTracking: false, cancellationToken: cancellationToken)
                ?? throw new NotFoundException("Şirket bulunamadı.");
            return mapper.Map<CompanyDto>(company);
        }
    }
}
