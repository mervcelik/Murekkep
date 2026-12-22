using AutoMapper;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Cariler.Commands.UpdateCari;

/// <summary>Cari bilgilerini düzenler. Aktiflik ayrı uçla değişir.</summary>
public sealed record UpdateCariCommand(
    Guid Id,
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
        : IRequestHandler<UpdateCariCommand, CariDto>
    {
        public async Task<CariDto> Handle(UpdateCariCommand request, CancellationToken cancellationToken)
        {
            var cari = await rules.GetAsync(request.Id, tracking: true, cancellationToken);
            await rules.EnsureTaxNumberUniqueAsync(request.TaxNumber, exceptId: cari.Id, cancellationToken);

            CariInfoValidator.Apply(request, cari);
            await cariler.UpdateAsync(cari, cancellationToken);
            return mapper.Map<CariDto>(cari);
        }
    }
}

public sealed class UpdateCariCommandValidator : AbstractValidator<UpdateCariCommand>
{
    public UpdateCariCommandValidator() => Include(new CariInfoValidator());
}
