using MediatR;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Common;
using Murekkep.Application.Features.CarryOvers.Models;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.CarryOvers.Queries.GetCarryOverStatus;

/// <summary>Yılın devir durumu ve hatırlatma (K-037); yıl verilmezse bugünün yılı (Europe/Istanbul).</summary>
public sealed record GetCarryOverStatusQuery(int? Year = null) : IRequest<CarryOverStatusDto>
{
    internal sealed class Handler(
        ICarryOverRunRepository runs,
        ICarryOverRepository carryOvers,
        ICariTransactionRepository transactions,
        TimeProvider timeProvider) : IRequestHandler<GetCarryOverStatusQuery, CarryOverStatusDto>
    {
        public async Task<CarryOverStatusDto> Handle(GetCarryOverStatusQuery request, CancellationToken cancellationToken)
        {
            var year = request.Year ?? BusinessCalendar.Today(timeProvider).Year;
            var run = await runs.Query().FirstOrDefaultAsync(r => r.Year == year, cancellationToken);

            var counts = await carryOvers.Query().Where(c => c.Year == year)
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Manual = g.Count(c => c.Source == CarryOverSource.Manual),
                    Stale = g.Count(c => c.IsStale),
                })
                .FirstOrDefaultAsync(cancellationToken);

            var needsReminder = false;
            if (run is null)
            {
                var previousStart = new DateOnly(year - 1, 1, 1);
                var previousEnd = new DateOnly(year - 1, 12, 31);
                needsReminder = await transactions.AnyAsync(t => t.Date >= previousStart && t.Date <= previousEnd, cancellationToken: cancellationToken);
            }

            var staleRunYears = await runs.Query().Where(r => r.IsStale).Select(r => r.Year).ToListAsync(cancellationToken);
            var staleRowYears = await carryOvers.Query().Where(c => c.IsStale).Select(c => c.Year).Distinct().ToListAsync(cancellationToken);
            var staleYears = staleRunYears.Union(staleRowYears).Order().ToList();

            return new CarryOverStatusDto(
                year,
                IsDone: run is not null,
                IsStale: staleYears.Contains(year),
                LastRunAt: run?.RunAt,
                NeedsReminder: needsReminder,
                CarryOverCount: counts?.Total ?? 0,
                ManualCount: counts?.Manual ?? 0,
                StaleCount: counts?.Stale ?? 0,
                StaleYears: staleYears);
        }
    }
}
