using MediatR;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Cariler.Commands.DeleteCari;

/// <summary>
/// Hareketi olmayan cariyi siler (yumuşak silme). Hareketi olan cari silinemez, pasifleştirilir
/// (01-PROJE-TANIMI.md §4) — hareketi olan cari `CARI_HAS_TRANSACTIONS` ile reddedilir.
/// </summary>
public sealed record DeleteCariCommand(Guid Id) : IRequest
{
    internal sealed class Handler(ICariRepository cariler, CariBusinessRules rules) : IRequestHandler<DeleteCariCommand>
    {
        public async Task Handle(DeleteCariCommand request, CancellationToken cancellationToken)
        {
            var cari = await rules.GetAsync(request.Id, tracking: true, cancellationToken);
            await rules.EnsureCanBeDeletedAsync(cari, cancellationToken);
            await cariler.DeleteAsync(cari, cancellationToken: cancellationToken);
        }
    }
}
