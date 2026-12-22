using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Murekkep.Application.Features.Invoices.Constants;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Invoices.Commands.DeleteOfficialPdf;

/// <summary>Faturanın resmi PDF'ini kaldırır (kayıt ve dosya).</summary>
public sealed record DeleteOfficialPdfCommand(Guid InvoiceId) : IRequest
{
    internal sealed class Handler(
        IInvoiceRepository invoices,
        IStoredFileRepository files,
        IFileStorage storage,
        InvoiceBusinessRules rules) : IRequestHandler<DeleteOfficialPdfCommand>
    {
        public async Task Handle(DeleteOfficialPdfCommand request, CancellationToken cancellationToken)
        {
            var invoice = await rules.GetWithDetailsAsync(request.InvoiceId, tracking: true, cancellationToken);
            var file = invoice.OfficialPdfFile ?? throw new NotFoundException("Faturada resmi PDF yok.", InvoiceErrors.PdfNotFound);

            invoice.OfficialPdfFileId = null;
            invoice.OfficialPdfFile = null;
            await invoices.SaveChangesAsync(cancellationToken);
            await files.DeleteAsync(file, permanent: true, cancellationToken);
            await storage.DeleteAsync(file.Path, cancellationToken);
        }
    }
}
