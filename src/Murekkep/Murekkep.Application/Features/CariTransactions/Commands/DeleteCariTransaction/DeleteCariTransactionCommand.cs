using MediatR;
using Murekkep.Application.Features.CariTransactions.Rules;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.CariTransactions.Commands.DeleteCariTransaction;

/// <summary>Elle girilen hareketi yumuşak siler (K-059); silinen hareket bakiyeye girmez.</summary>
public sealed record DeleteCariTransactionCommand(Guid Id) : IRequest
{
    internal sealed class Handler(ICariTransactionRepository transactions, CariTransactionBusinessRules rules)
        : IRequestHandler<DeleteCariTransactionCommand>
    {
        public async Task Handle(DeleteCariTransactionCommand request, CancellationToken cancellationToken)
        {
            var transaction = await rules.GetAsync(request.Id, tracking: true, cancellationToken);
            CariTransactionBusinessRules.EnsureManual(transaction);
            await transactions.DeleteAsync(transaction, cancellationToken: cancellationToken);
        }
    }
}
