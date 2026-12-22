using MediatR;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.Cariler.Rules;
using Murekkep.Application.Features.CariTransactions.Models;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.CariTransactions.Queries.GetCariBalance;

/// <summary>
/// Carinin bakiyesi; <c>AsOf</c> verilirse o gün dahil o güne kadarki hareketlerle. Bakiye her zaman hareketlerden
/// hesaplanır (02-MIMARI.md §6); silinen hareketler girmez.
/// </summary>
public sealed record GetCariBalanceQuery(Guid CariId, DateOnly? AsOf = null) : IRequest<CariBalanceDto>
{
    internal sealed class Handler(ICariTransactionRepository transactions, CariBusinessRules cariRules)
        : IRequestHandler<GetCariBalanceQuery, CariBalanceDto>
    {
        public async Task<CariBalanceDto> Handle(GetCariBalanceQuery request, CancellationToken cancellationToken)
        {
            await cariRules.GetAsync(request.CariId, tracking: false, cancellationToken);

            var query = transactions.Query().Where(t => t.CariId == request.CariId);
            if (request.AsOf is { } asOf) query = query.Where(t => t.Date <= asOf);

            var totals = await query
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Debit = g.Sum(t => t.DebitCredit == DebitCredit.Debit ? t.AmountTry : 0m),
                    Credit = g.Sum(t => t.DebitCredit == DebitCredit.Credit ? t.AmountTry : 0m),
                })
                .FirstOrDefaultAsync(cancellationToken);

            var debit = totals?.Debit ?? 0m;
            var credit = totals?.Credit ?? 0m;
            return new CariBalanceDto(request.CariId, request.AsOf, debit, credit, debit - credit);
        }
    }
}
