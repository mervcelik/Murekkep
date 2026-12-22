using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Murekkep.Application.Features.Invoices.Constants;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Services.Abstractions;

namespace Murekkep.Application.Features.Invoices.Queries.GetOfficialPdf;

/// <summary>Resmi PDF'i indirir. Başka şirketin faturası 404 olur (kiracı filtresi).</summary>
public sealed record GetOfficialPdfQuery(Guid InvoiceId) : IRequest<OfficialPdfContent>
{
    internal sealed class Handler(InvoiceBusinessRules rules, IFileStorage storage)
        : IRequestHandler<GetOfficialPdfQuery, OfficialPdfContent>
    {
        public async Task<OfficialPdfContent> Handle(GetOfficialPdfQuery request, CancellationToken cancellationToken)
        {
            var invoice = await rules.GetWithDetailsAsync(request.InvoiceId, tracking: false, cancellationToken);
            var file = invoice.OfficialPdfFile ?? throw new NotFoundException("Faturada resmi PDF yok.", InvoiceErrors.PdfNotFound);

            try
            {
                var stream = await storage.OpenReadAsync(file.Path, cancellationToken);
                return new OfficialPdfContent(stream, file.FileName, file.ContentType);
            }
            catch (FileNotFoundException)
            {
                throw new NotFoundException("Resmi PDF dosyası bulunamadı.", InvoiceErrors.PdfNotFound);
            }
        }
    }
}
