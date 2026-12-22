using MediatR;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Application.Features.Invoices.Profiles;
using Murekkep.Application.Features.Invoices.Rules;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Invoices.Queries.GetInvoiceById;

public sealed record GetInvoiceByIdQuery(Guid Id) : IRequest<InvoiceDto>
{
    internal sealed class Handler(InvoiceBusinessRules rules, ICariRepository cariler) : IRequestHandler<GetInvoiceByIdQuery, InvoiceDto>
    {
        public async Task<InvoiceDto> Handle(GetInvoiceByIdQuery request, CancellationToken cancellationToken)
        {
            var invoice = await rules.GetWithDetailsAsync(request.Id, tracking: false, cancellationToken);
            // Cari sonradan silinmiş (yumuşak) olsa da ünvanı gösterilir.
            var cari = await cariler.GetAsync(c => c.Id == invoice.CariId, withDeleted: true, enableTracking: false, cancellationToken: cancellationToken);
            return invoice.ToDto(cari?.Title ?? string.Empty);
        }
    }
}
