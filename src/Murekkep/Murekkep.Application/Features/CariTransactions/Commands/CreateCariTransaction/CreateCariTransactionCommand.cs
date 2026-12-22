using FluentValidation;
using MediatR;
using Murekkep.Application.Features.CariTransactions.Models;
using Murekkep.Application.Features.CariTransactions.Rules;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.CariTransactions.Commands.CreateCariTransaction;

/// <summary>Tahsilat, ödeme, çek, senet veya borç/alacak dekontu girişi (01-PROJE-TANIMI.md §5).</summary>
public sealed record CreateCariTransactionCommand(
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
        : IRequestHandler<CreateCariTransactionCommand, CariTransactionDto>
    {
        public async Task<CariTransactionDto> Handle(CreateCariTransactionCommand request, CancellationToken cancellationToken)
        {
            var cari = await rules.EnsureCariExistsAsync(request.CariId, cancellationToken);

            var id = Guid.CreateVersion7();
            var transaction = new CariTransaction { Id = id, SourceType = TransactionSourceType.Manual, SourceId = id };
            CariTransactionInfoValidator.Apply(request, transaction);
            await transactions.AddAsync(transaction, cancellationToken);
            return CariTransactionDto.From(transaction, cari.Title);
        }
    }
}

public sealed class CreateCariTransactionCommandValidator : AbstractValidator<CreateCariTransactionCommand>
{
    public CreateCariTransactionCommandValidator() => Include(new CariTransactionInfoValidator());
}
