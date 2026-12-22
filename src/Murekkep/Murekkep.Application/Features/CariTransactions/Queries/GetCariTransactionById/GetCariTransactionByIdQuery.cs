using MediatR;
using Murekkep.Application.Features.CariTransactions.Models;
using Murekkep.Application.Features.CariTransactions.Rules;

namespace Murekkep.Application.Features.CariTransactions.Queries.GetCariTransactionById;

public sealed record GetCariTransactionByIdQuery(Guid Id) : IRequest<CariTransactionDto>
{
    internal sealed class Handler(CariTransactionBusinessRules rules) : IRequestHandler<GetCariTransactionByIdQuery, CariTransactionDto>
    {
        public async Task<CariTransactionDto> Handle(GetCariTransactionByIdQuery request, CancellationToken cancellationToken)
        {
            var transaction = await rules.GetAsync(request.Id, tracking: false, cancellationToken);
            return CariTransactionDto.From(transaction, await rules.GetCariTitleAsync(transaction.CariId, cancellationToken));
        }
    }
}
