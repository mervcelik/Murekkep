using Core.Application.Pipelines.Transaction;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.CarryOvers.Models;
using Murekkep.Application.Features.CarryOvers.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.CarryOvers;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using Murekkep.Domain.ValueObjects;

namespace Murekkep.Application.Features.CarryOvers.Commands.SetManualCarryOver;

/// <summary>
/// Önceki yıl verisi olmayan cari için elle devir (açılış bakiyesi) girer veya günceller (01-PROJE-TANIMI.md §7).
/// Tutar carinin hareketlerine <c>Devir</c> hareketi olarak da yazılır; böylece bakiye ve ekstre onu içerir.
/// </summary>
public sealed record SetManualCarryOverCommand(Guid CariId, int Year, decimal Amount, DebitCredit DebitCredit)
    : IRequest<CarryOverDto>, ITransactionalRequest
{
    internal sealed class Handler(
        ICarryOverRepository carryOvers,
        ICarryOverLock carryOverLock,
        CarryOverBusinessRules rules) : IRequestHandler<SetManualCarryOverCommand, CarryOverDto>
    {
        public async Task<CarryOverDto> Handle(SetManualCarryOverCommand request, CancellationToken cancellationToken)
        {
            await carryOverLock.AcquireAsync(rules.CompanyId, cancellationToken);
            var cari = await rules.EnsureCariExistsAsync(request.CariId, cancellationToken);
            await rules.EnsureNoPriorDataAsync(request.CariId, request.Year, cancellationToken);

            var carryOver = await carryOvers.GetAsync(c => c.CariId == request.CariId && c.Year == request.Year,
                enableTracking: true, cancellationToken: cancellationToken);
            var isNew = carryOver is null;
            carryOver ??= new CarryOver { Id = Guid.CreateVersion7(), CariId = request.CariId, Year = request.Year };

            carryOver.Source = CarryOverSource.Manual;
            carryOver.Amount = Money.RoundAmount(request.Amount);
            carryOver.AmountTry = carryOver.Amount;
            carryOver.DebitCredit = request.DebitCredit;
            carryOver.IsStale = false;
            carryOver.CalculatedAt = null;

            if (isNew) carryOvers.Track(carryOver);
            await carryOvers.SaveChangesAsync(cancellationToken);
            await rules.SyncManualTransactionAsync(carryOver, cancellationToken);
            await carryOvers.SaveChangesAsync(cancellationToken);
            return CarryOverDto.From(carryOver, cari.Title);
        }
    }
}

public sealed class SetManualCarryOverCommandValidator : AbstractValidator<SetManualCarryOverCommand>
{
    public SetManualCarryOverCommandValidator(CarryOverBusinessRules rules)
    {
        RuleFor(x => x.CariId).NotEmpty().WithMessage("Cari seçin.");
        RuleFor(x => x.Year)
            .InclusiveBetween(CarryOverRules.MinYear, rules.MaxYear)
            .WithMessage($"Devir yılı {CarryOverRules.MinYear} ile {rules.MaxYear} arasında olmalı.");
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Tutar sıfırdan büyük olmalı.")
            .LessThanOrEqualTo(9_999_999_999_999_999.99m).WithMessage("Tutar çok büyük.")
            .Must(a => decimal.Round(a, 2) == a).WithMessage("Tutar en fazla 2 ondalık haneli olabilir.");
        RuleFor(x => x.DebitCredit).IsInEnum();
    }
}
