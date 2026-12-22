using Core.Application.Pipelines.Transaction;
using MediatR;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Invoices.Commands.DeleteInvoice;

/// <summary>
/// Faturayı yumuşak siler (K-059) ve bağlı cari hareketini kaldırır. Resmi PDF kalıcı dosyadır, diskte kalır
/// (silinen fatura veritabanında durduğu için dosyası da korunur).
/// </summary>
public sealed record DeleteInvoiceCommand(Guid Id) : IRequest, ITransactionalRequest
{
    internal sealed class Handler(IInvoiceRepository invoices, InvoiceBusinessRules rules) : IRequestHandler<DeleteInvoiceCommand>
    {
        public async Task Handle(DeleteInvoiceCommand request, CancellationToken cancellationToken)
        {
            var invoice = await rules.GetAsync(request.Id, cancellationToken);
            await invoices.DeleteAsync(invoice, cancellationToken: cancellationToken);
            await rules.DeleteTransactionAsync(invoice.Id, cancellationToken);
        }
    }
}
