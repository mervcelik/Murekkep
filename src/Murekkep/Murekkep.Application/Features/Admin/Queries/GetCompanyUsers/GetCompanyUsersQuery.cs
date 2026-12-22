using AutoMapper;
using Core.Application.Requests;
using Core.Application.Responses;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Admin.Models;
using Murekkep.Application.Features.Admin.Rules;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Admin.Queries.GetCompanyUsers;

public sealed record GetCompanyUsersQuery(Guid CompanyId, int Page = 1, int PageSize = PageRequest.DefaultPageSize)
    : IRequest<GetListResponse<AdminUserDto>>
{
    internal sealed class Handler(IUserRepository users, AdminBusinessRules rules, IMapper mapper)
        : IRequestHandler<GetCompanyUsersQuery, GetListResponse<AdminUserDto>>
    {
        public async Task<GetListResponse<AdminUserDto>> Handle(GetCompanyUsersQuery request, CancellationToken cancellationToken)
        {
            await rules.GetCompanyAsync(request.CompanyId, tracking: false, cancellationToken);
            var page = await users.GetListAsync(
                u => u.CompanyId == request.CompanyId,
                orderBy: q => q.OrderBy(u => u.FullName).ThenBy(u => u.Id),
                page: request.Page,
                pageSize: request.PageSize,
                cancellationToken: cancellationToken);
            return GetListResponse<AdminUserDto>.From(page, mapper.Map<AdminUserDto>);
        }
    }
}

public sealed class GetCompanyUsersQueryValidator : AbstractValidator<GetCompanyUsersQuery>
{
    public GetCompanyUsersQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PageRequest.MaxPageSize);
    }
}
