using MediatR;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Cariler.Commands.SetCariActive;

/// <summary>Cariyi pasifleştirir/aktifleştirir. Pasif cari listede filtrelenebilir, yeni harekette seçilmez.</summary>
public sealed record SetCariActiveCommand(Guid Id, bool IsActive) : IRequest
{
    internal sealed class Handler(ICariRepository cariler, CariBusinessRules rules) : IRequestHandler<SetCariActiveCommand>
    {
        public async Task Handle(SetCariActiveCommand request, CancellationToken cancellationToken)
        {
            var cari = await rules.GetAsync(request.Id, tracking: true, cancellationToken);
            if (cari.IsActive == request.IsActive) return;

            cari.IsActive = request.IsActive;
            await cariler.UpdateAsync(cari, cancellationToken);
        }
    }
}
