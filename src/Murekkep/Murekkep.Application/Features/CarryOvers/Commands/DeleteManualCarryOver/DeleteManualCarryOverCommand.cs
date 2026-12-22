using Core.Application.Pipelines.Transaction;
using MediatR;
using Murekkep.Application.Features.CarryOvers.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.CarryOvers.Commands.DeleteManualCarryOver;

/// <summary>Elle girilen devri ve hareketini siler. Hesaplanan devir silinemez (<c>CARRY_OVER_NOT_MANUAL</c>).</summary>
public sealed record DeleteManualCarryOverCommand(Guid Id) : IRequest, ITransactionalRequest
{
    internal sealed class Handler(
        ICarryOverRepository carryOvers,
        ICarryOverLock carryOverLock,
        CarryOverBusinessRules rules) : IRequestHandler<DeleteManualCarryOverCommand>
    {
        public async Task Handle(DeleteManualCarryOverCommand request, CancellationToken cancellationToken)
        {
            await carryOverLock.AcquireAsync(rules.CompanyId, cancellationToken);
            var carryOver = await rules.GetManualAsync(request.Id, cancellationToken);
            await rules.DeleteManualTransactionAsync(carryOver, cancellationToken);
            carryOvers.Remove(carryOver);
            await carryOvers.SaveChangesAsync(cancellationToken);
        }
    }
}
