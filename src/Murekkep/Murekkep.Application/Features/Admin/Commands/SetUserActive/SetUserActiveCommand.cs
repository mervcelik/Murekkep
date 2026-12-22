using Core.Application.Pipelines.Transaction;
using MediatR;
using Murekkep.Application.Features.Admin.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Admin.Commands.SetUserActive;

/// <summary>Kullanıcıyı pasifleştirir/aktifleştirir. Pasifleştirmede tüm oturumları anında düşer.</summary>
public sealed record SetUserActiveCommand(Guid Id, bool IsActive) : IRequest, ITransactionalRequest
{
    internal sealed class Handler(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        AdminBusinessRules rules,
        ISessionValidator sessionValidator,
        TimeProvider timeProvider) : IRequestHandler<SetUserActiveCommand>
    {
        public async Task Handle(SetUserActiveCommand request, CancellationToken cancellationToken)
        {
            var user = await rules.GetCompanyUserAsync(request.Id, cancellationToken);
            if (user.IsActive == request.IsActive) return;

            if (request.IsActive)
            {
                user.Activate();
                await users.UpdateAsync(user, cancellationToken);
                return;
            }

            user.Deactivate();
            await users.UpdateAsync(user, cancellationToken);
            await refreshTokens.RevokeAllForUserAsync(user.Id, timeProvider.GetUtcNow().UtcDateTime,
                RefreshTokenRevokeReasons.UserDeactivated, cancellationToken);
            sessionValidator.InvalidateUser(user.Id);
        }
    }
}
