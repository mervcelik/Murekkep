using Core.Application.Requests;
using Core.Application.Responses;
using Core.Persistence.Paging;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Features.CarryOvers.Models;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.CarryOvers.Queries.GetCarryOverList;

/// <summary>Yılın devirleri, cari ünvanına göre. <c>Search</c>: ünvan içinde arama.</summary>
public sealed record GetCarryOverListQuery(int Year, string? Search = null, int Page = 1, int PageSize = PageRequest.DefaultPageSize)
    : IRequest<GetListResponse<CarryOverDto>>
{
    internal sealed class Handler(ICarryOverRepository carryOvers, ICariRepository cariler)
        : IRequestHandler<GetCarryOverListQuery, GetListResponse<CarryOverDto>>
    {
        public async Task<GetListResponse<CarryOverDto>> Handle(GetCarryOverListQuery request, CancellationToken cancellationToken)
        {
            var query =
                from c in carryOvers.Query().Where(c => c.Year == request.Year)
                join cari in cariler.Query() on c.CariId equals cari.Id
                select new { c, cari.Title };
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(x => x.Title.Contains(term));
            }

            var page = await query
                .OrderBy(x => x.Title).ThenBy(x => x.c.Id)
                .Select(x => new CarryOverDto(x.c.Id, x.c.CariId, x.Title, x.c.Year, x.c.Amount, x.c.DebitCredit, x.c.Source,
                    x.c.IsStale, x.c.CalculatedAt, x.c.UpdatedAt))
                .ToPaginateAsync(request.Page, request.PageSize, cancellationToken);
            return GetListResponse<CarryOverDto>.From(page, x => x);
        }
    }
}

public sealed class GetCarryOverListQueryValidator : AbstractValidator<GetCarryOverListQuery>
{
    public GetCarryOverListQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PageRequest.MaxPageSize);
    }
}
