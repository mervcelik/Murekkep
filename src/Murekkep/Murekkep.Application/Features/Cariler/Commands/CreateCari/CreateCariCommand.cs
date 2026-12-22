using AutoMapper;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Cariler.Commands.CreateCari;

/// <summary>Yeni cari. Şirket (CompanyId) token'dan atanır (TenantInterceptor).</summary>
public sealed record CreateCariCommand(
    string Title,
    string TaxNumber,
    string? TaxOffice,
    string? Email,
    string? Phone,
    string? Address,
    string? City,
    string? District,
    string? ContactPerson,
    string? Note) : IRequest<CariDto>, ICariInfo
{
    internal sealed class Handler(ICariRepository cariler, CariBusinessRules rules, IMapper mapper)
        : IRequestHandler<CreateCariCommand, CariDto>
    {
        public async Task<CariDto> Handle(CreateCariCommand request, CancellationToken cancellationToken)
        {
            await rules.EnsureTaxNumberUniqueAsync(request.TaxNumber, exceptId: null, cancellationToken);

            var cari = new Cari { Id = Guid.CreateVersion7(), IsActive = true };
            CariInfoValidator.Apply(request, cari);
            await cariler.AddAsync(cari, cancellationToken);
            return mapper.Map<CariDto>(cari);
        }
    }
}

public sealed class CreateCariCommandValidator : AbstractValidator<CreateCariCommand>
{
    public CreateCariCommandValidator() => Include(new CariInfoValidator());
}
