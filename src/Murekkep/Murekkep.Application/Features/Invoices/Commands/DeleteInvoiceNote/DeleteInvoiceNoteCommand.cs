using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Invoices.Commands.DeleteInvoiceNote;

/// <summary>Faturadaki notu siler (yumuşak silme). Şirketteki herkes eşittir (01-PROJE-TANIMI.md §2).</summary>
public sealed record DeleteInvoiceNoteCommand(Guid InvoiceId, Guid NoteId) : IRequest
{
    internal sealed class Handler(IInvoiceRepository invoices, InvoiceBusinessRules rules, TimeProvider timeProvider)
        : IRequestHandler<DeleteInvoiceNoteCommand>
    {
        public async Task Handle(DeleteInvoiceNoteCommand request, CancellationToken cancellationToken)
        {
            var invoice = await rules.GetWithDetailsAsync(request.InvoiceId, tracking: true, cancellationToken);
            var note = invoice.Notes.FirstOrDefault(n => n.Id == request.NoteId)
                       ?? throw new NotFoundException("Not bulunamadı.");
            note.DeletedAt = timeProvider.GetUtcNow().UtcDateTime;
            await invoices.SaveChangesAsync(cancellationToken);
        }
    }
}
