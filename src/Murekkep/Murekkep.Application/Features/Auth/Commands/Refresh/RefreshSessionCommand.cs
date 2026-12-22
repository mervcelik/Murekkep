using Core.CrossCuttingConcerns.Exceptions;
using Core.Security.Tokens;
using MediatR;
using Microsoft.Extensions.Logging;
using Murekkep.Application.Features.Auth.Constants;
using Murekkep.Application.Features.Auth.Models;
using Murekkep.Application.Features.Auth.Rules;
using Murekkep.Application.Features.Auth.Services;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Auth.Commands.Refresh;

/// <summary>
/// Refresh token rotasyonu: geçerli token iptal edilir, aynı aileden yenisi verilir.
/// Daha önce kullanılmış (yerine yenisi verilmiş) bir token gelirse aile komple iptal edilir.
/// Transaction'a alınmaz: aile iptali, ardından fırlatılan hatayla geri alınmamalı. Eski token'ın
/// "kullanıldı" işareti tek atomik UPDATE ile konur; eşzamanlı iki yenilemeden sadece biri kazanır.
/// </summary>
public sealed record RefreshSessionCommand(string? RefreshToken, ClientType ClientType = ClientType.Web)
    : IRequest<AuthResult>
{
    public override string ToString() => $"RefreshSessionCommand {{ ClientType = {ClientType} }}";

    internal sealed class Handler(
        IRefreshTokenRepository refreshTokens,
        IUserRepository users,
        AuthBusinessRules rules,
        AuthSessionIssuer sessions,
        TimeProvider timeProvider,
        ILogger<RefreshSessionCommand> logger) : IRequestHandler<RefreshSessionCommand, AuthResult>
    {
        public async Task<AuthResult> Handle(RefreshSessionCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                throw AuthBusinessRules.InvalidRefreshToken();

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var hash = SecureToken.Hash(request.RefreshToken);
            var token = await refreshTokens.GetAsync(t => t.TokenHash == hash, enableTracking: false, cancellationToken: cancellationToken)
                ?? throw AuthBusinessRules.InvalidRefreshToken();

            if (token.ReplacedById is not null)
            {
                // Rotasyonla değiştirilmiş token tekrar kullanıldı: çalınmış olabilir, aileyi düşür.
                logger.LogWarning("Refresh token tekrar kullanıldı; aile {FamilyId} iptal ediliyor (kullanıcı {UserId}).",
                    token.FamilyId, token.UserId);
                await refreshTokens.RevokeFamilyAsync(token.FamilyId, now, RefreshTokenRevokeReasons.ReuseDetected, cancellationToken);
                throw new UnauthorizedException("Oturumunuz güvenlik nedeniyle sonlandırıldı. Lütfen tekrar giriş yapın.",
                    AuthErrors.RefreshTokenReused);
            }

            if (!token.IsActive(now))
                throw AuthBusinessRules.InvalidRefreshToken();

            var user = await users.GetAsync(u => u.Id == token.UserId, enableTracking: false, cancellationToken: cancellationToken)
                ?? throw AuthBusinessRules.InvalidRefreshToken();
            var company = await rules.EnsureCanSignInAsync(user, cancellationToken);

            var newId = Guid.CreateVersion7();
            if (!await refreshTokens.TryMarkRotatedAsync(token.Id, newId, now, cancellationToken))
                throw AuthBusinessRules.InvalidRefreshToken(); // aynı anda başka bir yenileme kazandı

            return await sessions.IssueAsync(user, company, request.ClientType, token.IsPersistent, token.FamilyId, newId,
                fixedExpiresAt: token.IsPersistent ? null : token.ExpiresAt, cancellationToken: cancellationToken);
        }
    }
}
