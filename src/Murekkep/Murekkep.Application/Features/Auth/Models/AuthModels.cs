using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Auth.Models;

public sealed record CompanySummaryDto(Guid Id, string Title);

/// <summary><c>GET /auth/me</c> ve giriş yanıtındaki kullanıcı bilgisi.</summary>
public sealed record CurrentUserDto(
    Guid Id,
    string FullName,
    string Email,
    Role Role,
    bool MustChangePassword,
    CompanySummaryDto? Company);

/// <summary>
/// Giriş/yenileme sonucu. Refresh token web istemcisinde cookie'ye yazılır ve gövdeden çıkarılır;
/// mobilde gövdede döner (WebAPI katmanı karar verir).
/// </summary>
public sealed record AuthResult(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    CurrentUserDto User,
    bool IsPersistent = true);
