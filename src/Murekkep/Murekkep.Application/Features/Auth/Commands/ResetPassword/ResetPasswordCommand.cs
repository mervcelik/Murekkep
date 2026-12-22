using Core.Application.Pipelines.Transaction;
using Core.CrossCuttingConcerns.Exceptions;
using Core.Security.Hashing;
using Core.Security.Tokens;
using FluentValidation;
using MediatR;
using Murekkep.Application.Common;
using Murekkep.Application.Features.Auth.Constants;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Auth.Commands.ResetPassword;

/// <summary>
/// Maildeki bağlantıyla yeni şifre belirlenir. Token tek kullanımlıktır; kullanıcının tüm oturumları düşer.
/// </summary>
public sealed record ResetPasswordCommand(string Token, string NewPassword) : IRequest, ITransactionalRequest
{
    public override string ToString() => nameof(ResetPasswordCommand);

    internal sealed class Handler(
        IPasswordResetTokenRepository resetTokens,
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IPasswordHasher passwordHasher,
        ISessionValidator sessionValidator,
        TimeProvider timeProvider) : IRequestHandler<ResetPasswordCommand>
    {
        public async Task Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var hash = SecureToken.Hash(request.Token);
            var token = await resetTokens.GetAsync(t => t.TokenHash == hash, cancellationToken: cancellationToken);
            if (token is null || !token.IsUsable(now))
                throw InvalidToken();

            var user = await users.GetAsync(u => u.Id == token.UserId, cancellationToken: cancellationToken);
            if (user is not { IsActive: true })
                throw InvalidToken();

            user.SetPasswordByUser(passwordHasher.Hash(request.NewPassword));
            await users.UpdateAsync(user, cancellationToken);

            await resetTokens.InvalidateAllForUserAsync(user.Id, now, cancellationToken);
            await refreshTokens.RevokeAllForUserAsync(user.Id, now, RefreshTokenRevokeReasons.PasswordChanged, cancellationToken);
            sessionValidator.InvalidateUser(user.Id);
        }

        private static BusinessException InvalidToken() =>
            new(AuthErrors.InvalidResetToken, "Şifre sıfırlama bağlantısı geçersiz veya süresi dolmuş. Yeni bağlantı isteyin.");
    }
}

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("Bağlantı geçersiz.").MaximumLength(200);
        RuleFor(x => x.NewPassword).StrongPassword();
    }
}
