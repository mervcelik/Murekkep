using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Murekkep.Application.Features.Auth.Models;
using Murekkep.Application.Features.Auth.Services;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;

namespace Murekkep.Application.Features.Auth.Queries.GetMe;

public sealed record GetMeQuery : IRequest<CurrentUserDto>
{
    internal sealed class Handler(ICurrentUser currentUser, IUserRepository users, ICompanyRepository companies)
        : IRequestHandler<GetMeQuery, CurrentUserDto>
    {
        public async Task<CurrentUserDto> Handle(GetMeQuery request, CancellationToken cancellationToken)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedException("Oturum bulunamadı.");
            var user = await users.GetAsync(u => u.Id == userId, enableTracking: false, cancellationToken: cancellationToken)
                ?? throw new UnauthorizedException("Oturum bulunamadı.");
            var company = user.CompanyId is { } companyId
                ? await companies.GetAsync(c => c.Id == companyId, enableTracking: false, cancellationToken: cancellationToken)
                : null;

            return AuthSessionIssuer.ToDto(user, company);
        }
    }
}
