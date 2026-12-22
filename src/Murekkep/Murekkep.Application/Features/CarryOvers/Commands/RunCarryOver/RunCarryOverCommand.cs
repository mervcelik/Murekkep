using Core.Application.Pipelines.Transaction;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.CarryOvers.Models;
using Murekkep.Application.Features.CarryOvers.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.CarryOvers;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.CarryOvers.Commands.RunCarryOver;

/// <summary>
/// "Devir yap" / "Yeniden hesapla" (K-036, K-065): yılın devirlerini hesaplar ve devri yapılmış sonraki yıllara
/// zincirleme uygular. İdempotenttir; şirket kilidiyle aynı anda tek devir çalışır. Elle girilen devir, hesaplanan
/// değer farklıysa <paramref name="OverwriteManual"/> olmadan ezilmez — çakışma olarak döner.
/// </summary>
public sealed record RunCarryOverCommand(int Year, bool OverwriteManual = false)
    : IRequest<RunCarryOverResultDto>, ITransactionalRequest
{
    internal sealed class Handler(
        ICarryOverRepository carryOvers,
        ICarryOverRunRepository runs,
        ICariRepository cariler,
        ICarryOverLock carryOverLock,
        CarryOverBusinessRules rules,
        TimeProvider timeProvider) : IRequestHandler<RunCarryOverCommand, RunCarryOverResultDto>
    {
        public async Task<RunCarryOverResultDto> Handle(RunCarryOverCommand request, CancellationToken cancellationToken)
        {
            await carryOverLock.AcquireAsync(rules.CompanyId, cancellationToken);

            var laterYears = await runs.Query().Where(r => r.Year > request.Year).Select(r => r.Year).ToListAsync(cancellationToken);
            int[] years = [request.Year, .. laterYears.Order()];

            int created = 0, updated = 0, removed = 0;
            var conflicts = new List<ManualCarryOverConflictDto>();

            // Yıllar sırayla ve her yıl ayrı kaydedilir: bir yılda elle devrin ezilmesi (hareket silinir) sonraki
            // yılları "güncel değil" yapar; onlar da bu döngüde hemen yeniden hesaplanır.
            foreach (var year in years)
            {
                var now = timeProvider.GetUtcNow().UtcDateTime;
                var balances = await rules.BalancesBeforeAsync(year, cariId: null, cancellationToken);
                var existing = await carryOvers.Query().AsTracking().Where(c => c.Year == year).ToListAsync(cancellationToken);
                var yearConflicts = new List<CarryOver>();

                foreach (var carryOver in existing)
                {
                    var computed = balances.GetValueOrDefault(carryOver.CariId);
                    if (carryOver.Source == CarryOverSource.Manual)
                    {
                        if (computed == 0) continue; // önceki yıl verisi hâlâ yok: elle devir geçerli
                        if (!request.OverwriteManual)
                        {
                            carryOver.IsStale = true;
                            yearConflicts.Add(carryOver);
                            continue;
                        }
                        await rules.DeleteManualTransactionAsync(carryOver, cancellationToken);
                        carryOver.Source = CarryOverSource.Calculated;
                        Apply(carryOver, computed, now);
                        updated++;
                    }
                    else if (computed == 0)
                    {
                        carryOvers.Remove(carryOver); // K-066
                        removed++;
                    }
                    else
                    {
                        if (carryOver.AmountTry != Math.Abs(computed) || carryOver.DebitCredit != CarryOverRules.DebitCreditOf(computed))
                            updated++;
                        Apply(carryOver, computed, now);
                    }
                }

                var known = existing.Select(c => c.CariId).ToHashSet();
                foreach (var (cariId, balance) in balances.Where(b => !known.Contains(b.Key)))
                {
                    var carryOver = new CarryOver { Id = Guid.CreateVersion7(), CariId = cariId, Year = year, Source = CarryOverSource.Calculated };
                    Apply(carryOver, balance, now);
                    carryOvers.Track(carryOver);
                    created++;
                }

                var run = await runs.Query().AsTracking().FirstOrDefaultAsync(r => r.Year == year, cancellationToken);
                if (run is null)
                {
                    run = new CarryOverRun { Id = Guid.CreateVersion7(), Year = year };
                    await runs.AddAsync(run, cancellationToken);
                }
                run.RunAt = now;
                run.IsStale = yearConflicts.Count > 0;
                await carryOvers.SaveChangesAsync(cancellationToken);

                if (yearConflicts.Count > 0)
                {
                    var ids = yearConflicts.Select(c => c.CariId).ToList();
                    var titles = await cariler.Query().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Title, cancellationToken);
                    conflicts.AddRange(yearConflicts.Select(c =>
                    {
                        var computed = balances[c.CariId];
                        return new ManualCarryOverConflictDto(c.Id, c.CariId, titles.GetValueOrDefault(c.CariId, ""), year,
                            c.Amount, c.DebitCredit, Math.Abs(computed), CarryOverRules.DebitCreditOf(computed));
                    }));
                }
            }

            return new RunCarryOverResultDto(request.Year, years, created, updated, removed, conflicts);
        }

        private static void Apply(CarryOver carryOver, decimal balance, DateTime now)
        {
            carryOver.DebitCredit = CarryOverRules.DebitCreditOf(balance)!.Value;
            carryOver.Amount = Math.Abs(balance);
            carryOver.AmountTry = carryOver.Amount;
            carryOver.IsStale = false;
            carryOver.CalculatedAt = now;
        }
    }
}

public sealed class RunCarryOverCommandValidator : AbstractValidator<RunCarryOverCommand>
{
    public RunCarryOverCommandValidator(CarryOverBusinessRules rules) =>
        RuleFor(x => x.Year)
            .InclusiveBetween(CarryOverRules.MinYear, rules.MaxYear)
            .WithMessage($"Devir yılı {CarryOverRules.MinYear} ile {rules.MaxYear} arasında olmalı.");
}
