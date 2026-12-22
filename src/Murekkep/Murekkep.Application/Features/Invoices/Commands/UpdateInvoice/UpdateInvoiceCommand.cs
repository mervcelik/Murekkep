using Core.Application.Pipelines.Transaction;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Application.Features.Invoices.Profiles;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Invoices.Commands.UpdateInvoice;

/// <summary>Faturayı düzenler: kalemler baştan kurulur, toplamlar ve cari hareketi yeniden hesaplanır.</summary>
public sealed record UpdateInvoiceCommand(
    Guid Id,
    Guid CariId,
    InvoiceDirection Direction,
    InvoiceKind Kind,
    string InvoiceNo,
    Guid? Ettn,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    int? WithholdingTenths,
    IReadOnlyList<InvoiceLineInputModel> Lines) : IRequest<InvoiceDto>, IInvoiceInfo, ITransactionalRequest
{
    internal sealed class Handler(IInvoiceRepository invoices, InvoiceBusinessRules rules)
        : IRequestHandler<UpdateInvoiceCommand, InvoiceDto>
    {
        public async Task<InvoiceDto> Handle(UpdateInvoiceCommand request, CancellationToken cancellationToken)
        {
            var invoice = await rules.GetWithDetailsAsync(request.Id, tracking: true, cancellationToken);
            var cari = await rules.EnsureCariExistsAsync(request.CariId, cancellationToken);
            await rules.EnsureUniqueAsync(request, exceptId: invoice.Id, cancellationToken);

            InvoiceInfoValidator.Apply(request, invoice);
            await invoices.SaveChangesAsync(cancellationToken);
            await rules.SyncTransactionAsync(invoice, cancellationToken);
            return invoice.ToDto(cari.Title);
        }
    }
}

public sealed class UpdateInvoiceCommandValidator : AbstractValidator<UpdateInvoiceCommand>
{
    public UpdateInvoiceCommandValidator() => Include(new InvoiceInfoValidator());
}
