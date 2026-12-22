using Core.Application.Requests;
using Core.Application.Responses;
using Core.Persistence.Paging;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Admin.Models;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Admin.Queries.GetCompanyList;

/// <summary>Şirket listesi: ünvan veya vergi no ile arama, aktif/pasif filtresi, ünvana göre sıralı.</summary>
public sealed record GetCompanyListQuery(string? Search, bool? IsActive, int Page = 1, int PageSize = PageRequest.DefaultPageSize)
    : IRequest<GetListResponse<AdminCompanyListItemDto>>
{
    internal sealed class Handler(ICompanyRepository companies)
        : IRequestHandler<GetCompanyListQuery, GetListResponse<AdminCompanyListItemDto>>
    {
        public async Task<GetListResponse<AdminCompanyListItemDto>> Handle(GetCompanyListQuery request, CancellationToken cancellationToken)
        {
            var query = companies.Query();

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
                .Select(c => new AdminCompanyListItemDto(c.Id, c.Title, c.TaxNumber, c.Users.Count, c.CreatedAt, c.IsActive))
                .ToPaginateAsync(request.Page, request.PageSize, cancellationToken);

            return GetListResponse<AdminCompanyListItemDto>.From(page, x => x);
        }
    }
}

public sealed class GetCompanyListQueryValidator : AbstractValidator<GetCompanyListQuery>
{
    public GetCompanyListQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PageRequest.MaxPageSize);
        RuleFor(x => x.Search).MaximumLength(100);
    }
}
