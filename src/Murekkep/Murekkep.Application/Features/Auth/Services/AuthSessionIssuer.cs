using Core.Security.JWT;
using Core.Security.Tokens;
using Microsoft.Extensions.Options;
using Murekkep.Application.Features.Auth.Models;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Auth.Services;

/// <summary>Bir kullanıcı için yeni oturum (access + refresh token) üretir ve refresh token'ı kaydeder.</summary>
public sealed class AuthSessionIssuer(
    IRefreshTokenRepository refreshTokens,
    IAccessTokenService accessTokens,
    IRequestInfo requestInfo,
    IOptions<TokenOptions> tokenOptions,
    TimeProvider timeProvider)
{
    /// <param name="persistent">"Beni hatırla" (K-063). Mobil istemcide her zaman kalıcıdır.</param>
    /// <param name="familyId">Rotasyonda eski token'ın ailesi; yeni girişte null (yeni aile).</param>
    /// <param name="tokenId">Önceden belirlenmiş kimlik (rotasyonda eski token'a <c>ReplacedById</c> yazmak için).</param>
    /// <param name="fixedExpiresAt">Kalıcı olmayan oturumun rotasyonunda eski token'ın bitişi (uzamaz).</param>
    public async Task<AuthResult> IssueAsync(
        User user,
        Company? company,
        ClientType clientType,
        bool persistent,
        Guid? familyId = null,
        Guid? tokenId = null,
        DateTime? fixedExpiresAt = null,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        persistent |= clientType == ClientType.Mobile;
        var options = tokenOptions.Value;
        var expiresAt = persistent
            ? now.AddDays(options.RefreshTokenExpirationDays)
            : fixedExpiresAt ?? now.AddHours(options.SessionRefreshTokenExpirationHours);
        var raw = SecureToken.Generate();
        var refresh = new RefreshToken
        {
            Id = tokenId ?? Guid.CreateVersion7(),
            UserId = user.Id,
            TokenHash = SecureToken.Hash(raw),
            FamilyId = familyId ?? Guid.CreateVersion7(),
            ExpiresAt = expiresAt,
            IsPersistent = persistent,
            CreatedByIp = requestInfo.IpAddress,
            ClientType = clientType,
        };
        await refreshTokens.AddAsync(refresh, cancellationToken);

        var access = accessTokens.Create(user);
        return new AuthResult(access.Token, access.ExpiresAt, raw, refresh.ExpiresAt, ToDto(user, company), persistent);
    }

    public static CurrentUserDto ToDto(User user, Company? company) => new(
        user.Id,
        user.FullName,
        user.Email,
        user.Role,
        user.MustChangePassword,
        company is null ? null : new CompanySummaryDto(company.Id, company.Title));
}
