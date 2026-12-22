using Core.Security.Tokens;
using MediatR;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Auth.Commands.Logout;

/// <summary>Verilen refresh token'ı iptal eder. Token yoksa/geçersizse sessizce başarılı döner.</summary>
public sealed record LogoutCommand(string? RefreshToken) : IRequest
{
    public override string ToString() => nameof(LogoutCommand);

    internal sealed class Handler(IRefreshTokenRepository refreshTokens, TimeProvider timeProvider)
        : IRequestHandler<LogoutCommand>
    {
        public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken)) return;

            var hash = SecureToken.Hash(request.RefreshToken);
            var token = await refreshTokens.GetAsync(t => t.TokenHash == hash, cancellationToken: cancellationToken);
            if (token is null || token.RevokedAt is not null) return;

            token.Revoke(timeProvider.GetUtcNow().UtcDateTime, RefreshTokenRevokeReasons.Logout);
            await refreshTokens.UpdateAsync(token, cancellationToken);
        }
    }
}
