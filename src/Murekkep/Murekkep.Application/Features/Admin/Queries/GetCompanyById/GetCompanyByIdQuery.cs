using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Admin.Models;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Admin.Queries.GetCompanyById;

public sealed record GetCompanyByIdQuery(Guid Id) : IRequest<AdminCompanyDto>
{
    internal sealed class Handler(ICompanyRepository companies) : IRequestHandler<GetCompanyByIdQuery, AdminCompanyDto>
    {
        public async Task<AdminCompanyDto> Handle(GetCompanyByIdQuery request, CancellationToken cancellationToken) =>
            await companies.Query()
                .Where(c => c.Id == request.Id)
                .Select(c => new AdminCompanyDto(c.Id, c.Title, c.TaxNumber, c.TaxOffice, c.Address, c.City, c.District,
                    c.Phone, c.Email, c.IsActive, c.Users.Count, c.CreatedAt))
                .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Şirket bulunamadı.");
    }
}
