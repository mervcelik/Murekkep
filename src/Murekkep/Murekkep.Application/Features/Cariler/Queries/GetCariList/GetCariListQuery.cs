using Core.Application.Requests;
using Core.Application.Responses;
using Core.Persistence.Paging;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Cariler.Queries.GetCariList;

/// <summary>
/// Cari listesi: ünvan (Türkçe büyük/küçük harf ve aksan duyarsız, <c>Turkish_100_CI_AI</c>) veya vergi no ile arama,
/// aktif/pasif filtresi, ünvana göre sıralı.
/// </summary>
public sealed record GetCariListQuery(string? Search, bool? IsActive, int Page = 1, int PageSize = PageRequest.DefaultPageSize)
    : IRequest<GetListResponse<CariListItemDto>>
{
    internal sealed class Handler(ICariRepository cariler) : IRequestHandler<GetCariListQuery, GetListResponse<CariListItemDto>>
    {
        public async Task<GetListResponse<CariListItemDto>> Handle(GetCariListQuery request, CancellationToken cancellationToken)
        {
            var query = cariler.Query();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(c => c.Title.Contains(term) || c.TaxNumber.Contains(term));
            }

            if (request.IsActive is { } isActive)
                query = query.Where(c => c.IsActive == isActive);

            var page = await query
                .OrderBy(c => c.Title)
                .ThenBy(c => c.Id)
                .Select(c => new CariListItemDto(c.Id, c.Title, c.TaxNumber, c.City, c.Phone, c.Email, c.IsActive))
                .ToPaginateAsync(request.Page, request.PageSize, cancellationToken);

            return GetListResponse<CariListItemDto>.From(page, x => x);
        }
    }
}

public sealed class GetCariListQueryValidator : AbstractValidator<GetCariListQuery>
{
    public GetCariListQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PageRequest.MaxPageSize);
        RuleFor(x => x.Search).MaximumLength(100);
    }
}
