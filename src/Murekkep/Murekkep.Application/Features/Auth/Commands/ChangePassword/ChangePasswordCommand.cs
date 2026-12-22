using Core.Application.Pipelines.Transaction;
using Core.CrossCuttingConcerns.Exceptions;
using Core.Security.Hashing;
using Core.Security.Tokens;
using FluentValidation;
using MediatR;
using Murekkep.Application.Common;
using Murekkep.Application.Features.Auth.Models;
using Murekkep.Application.Features.Auth.Rules;
using Murekkep.Application.Features.Auth.Services;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Auth.Commands.ChangePassword;

/// <summary>
/// Oturumdaki kullanıcı şifresini değiştirir. Tüm oturumları (diğer cihazlar dahil) düşer;
/// bu cihaz için yeni oturum döner, kullanıcı çalışmaya devam eder. Yeni oturum, bu cihazdaki mevcut
/// oturumun türünü ("beni hatırla", K-063) korur; mevcut refresh token bulunamazsa kalıcı olmayan oturum verilir.
/// </summary>
public sealed record ChangePasswordCommand(
    string CurrentPassword,
    string NewPassword,
    ClientType ClientType = ClientType.Web,
    string? CurrentRefreshToken = null)
    : IRequest<AuthResult>, ITransactionalRequest
{
    public override string ToString() => nameof(ChangePasswordCommand);

    internal sealed class Handler(
        ICurrentUser currentUser,
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IPasswordHasher passwordHasher,
        ISessionValidator sessionValidator,
        AuthBusinessRules rules,
        AuthSessionIssuer sessions,
        TimeProvider timeProvider) : IRequestHandler<ChangePasswordCommand, AuthResult>
    {
        public async Task<AuthResult> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedException("Oturum bulunamadı.");
            var user = await users.GetAsync(u => u.Id == userId, cancellationToken: cancellationToken)
                ?? throw new UnauthorizedException("Oturum bulunamadı.");

            rules.EnsureCurrentPasswordValid(user, request.CurrentPassword);
            rules.EnsureNewPasswordDifferent(user, request.NewPassword);
            var company = await rules.EnsureCanSignInAsync(user, cancellationToken);

            var persistent = false;
            if (!string.IsNullOrWhiteSpace(request.CurrentRefreshToken))
            {
                var hash = SecureToken.Hash(request.CurrentRefreshToken);
                var current = await refreshTokens.GetAsync(t => t.TokenHash == hash && t.UserId == user.Id,
                    enableTracking: false, cancellationToken: cancellationToken);
                persistent = current?.IsPersistent ?? false;
            }

            user.SetPasswordByUser(passwordHasher.Hash(request.NewPassword));
            await users.UpdateAsync(user, cancellationToken);

            await refreshTokens.RevokeAllForUserAsync(user.Id, timeProvider.GetUtcNow().UtcDateTime,
                RefreshTokenRevokeReasons.PasswordChanged, cancellationToken);
            sessionValidator.InvalidateUser(user.Id);

            return await sessions.IssueAsync(user, company, request.ClientType, persistent, cancellationToken: cancellationToken);
        }
    }
}

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Mevcut şifre boş olamaz.");
        RuleFor(x => x.NewPassword).StrongPassword();
        RuleFor(x => x.ClientType).IsInEnum();
    }
}
