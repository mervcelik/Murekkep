using Core.Application.Requests;
using Core.Application.Responses;
using Core.Persistence.Paging;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Invoices.Queries.GetInvoiceList;

/// <summary>Fatura listesi: yön, tarih aralığı, cari ve fatura no filtresi; en yeni tarih önce.</summary>
public sealed record GetInvoiceListQuery(
    InvoiceDirection? Direction,
    DateOnly? From,
    DateOnly? To,
    Guid? CariId,
    string? Search,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize) : IRequest<GetListResponse<InvoiceListItemDto>>
{
    internal sealed class Handler(IInvoiceRepository invoices) : IRequestHandler<GetInvoiceListQuery, GetListResponse<InvoiceListItemDto>>
    {
        public async Task<GetListResponse<InvoiceListItemDto>> Handle(GetInvoiceListQuery request, CancellationToken cancellationToken)
        {
            var query = invoices.Query();

            if (request.Direction is { } direction) query = query.Where(i => i.Direction == direction);
            if (request.From is { } from) query = query.Where(i => i.InvoiceDate >= from);
            if (request.To is { } to) query = query.Where(i => i.InvoiceDate <= to);
            if (request.CariId is { } cariId) query = query.Where(i => i.CariId == cariId);
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(i => i.InvoiceNo.Contains(term));
            }

            var page = await query
                .OrderByDescending(i => i.InvoiceDate)
                .ThenByDescending(i => i.CreatedAt)
                .ThenBy(i => i.Id)
                .Select(i => new InvoiceListItemDto(
                    i.Id, i.Direction, i.Kind, i.InvoiceNo, i.InvoiceDate, i.DueDate, i.CariId,
                    i.Cari != null ? i.Cari.Title : string.Empty,
                    i.GrandTotal, i.PayableTotal, i.OfficialPdfFileId != null))
                .ToPaginateAsync(request.Page, request.PageSize, cancellationToken);

            return GetListResponse<InvoiceListItemDto>.From(page, x => x);
        }
    }
}

public sealed class GetInvoiceListQueryValidator : AbstractValidator<GetInvoiceListQuery>
{
    public GetInvoiceListQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PageRequest.MaxPageSize);
        RuleFor(x => x.Search).MaximumLength(Domain.Entities.Invoice.InvoiceNoMaxLength);
        RuleFor(x => x.Direction).IsInEnum().When(x => x.Direction is not null);
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From is not null && x.To is not null)
            .WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
    }
}
