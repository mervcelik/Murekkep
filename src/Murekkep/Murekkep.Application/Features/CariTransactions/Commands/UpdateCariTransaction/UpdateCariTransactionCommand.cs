using FluentValidation;
using MediatR;
using Murekkep.Application.Features.CariTransactions.Models;
using Murekkep.Application.Features.CariTransactions.Rules;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.CariTransactions.Commands.UpdateCariTransaction;

/// <summary>Elle girilen hareketi günceller; faturaya bağlı hareket reddedilir (<c>TRANSACTION_MANAGED_BY_INVOICE</c>).</summary>
public sealed record UpdateCariTransactionCommand(
    Guid Id,
    Guid CariId,
    TransactionType Type,
    DateOnly Date,
    DateOnly? DueDate,
    string? DocumentNo,
    string? Description,
    decimal Amount,
    PaymentMethod? PaymentMethod,
    InstrumentInputModel? Instrument) : IRequest<CariTransactionDto>, ICariTransactionInfo
{
    internal sealed class Handler(ICariTransactionRepository transactions, CariTransactionBusinessRules rules)
        : IRequestHandler<UpdateCariTransactionCommand, CariTransactionDto>
    {
        public async Task<CariTransactionDto> Handle(UpdateCariTransactionCommand request, CancellationToken cancellationToken)
        {
            var transaction = await rules.GetAsync(request.Id, tracking: true, cancellationToken);
            CariTransactionBusinessRules.EnsureManual(transaction);
            var cari = await rules.EnsureCariExistsAsync(request.CariId, cancellationToken);

            CariTransactionInfoValidator.Apply(request, transaction);
            await transactions.UpdateAsync(transaction, cancellationToken);
            return CariTransactionDto.From(transaction, cari.Title);
        }
    }
}

public sealed class UpdateCariTransactionCommandValidator : AbstractValidator<UpdateCariTransactionCommand>
{
    public UpdateCariTransactionCommandValidator() => Include(new CariTransactionInfoValidator());
}
