using Core.Security.Tokens;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Murekkep.Application.Common;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Auth.Commands.ForgotPassword;

/// <summary>
/// Şifre sıfırlama bağlantısı gönderir. E-postanın kayıtlı olup olmadığı yanıttan anlaşılmaz:
/// her durumda başarılı döner (02-MIMARI.md §10).
/// </summary>
public sealed record ForgotPasswordCommand(string Email) : IRequest
{
    internal sealed class Handler(
        IUserRepository users,
        ICompanyRepository companies,
        IPasswordResetTokenRepository resetTokens,
        ISystemMailSender mailSender,
        TimeProvider timeProvider,
        ILogger<ForgotPasswordCommand> logger) : IRequestHandler<ForgotPasswordCommand>
    {
        public async Task Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
        {
            var normalized = User.NormalizeEmail(request.Email);
            var user = await users.GetAsync(u => u.NormalizedEmail == normalized, enableTracking: false, cancellationToken: cancellationToken);
            if (user is not { IsActive: true })
            {
                logger.LogInformation("Şifre sıfırlama: kayıtlı/aktif kullanıcı yok, mail gönderilmedi.");
                return;
            }

            if (user.Role == Role.CompanyUser
                && !await companies.AnyAsync(c => c.Id == user.CompanyId && c.IsActive, cancellationToken: cancellationToken))
            {
                logger.LogInformation("Şifre sıfırlama: şirket pasif, mail gönderilmedi (kullanıcı {UserId}).", user.Id);
                return;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            await resetTokens.InvalidateAllForUserAsync(user.Id, now, cancellationToken);

            var raw = SecureToken.Generate();
            await resetTokens.AddAsync(new PasswordResetToken
            {
                Id = Guid.CreateVersion7(),
                UserId = user.Id,
                TokenHash = SecureToken.Hash(raw),
                ExpiresAt = now.Add(PasswordResetToken.Lifetime),
            }, cancellationToken);

            try
            {
                await mailSender.SendPasswordResetAsync(user.Email, user.FullName, raw, cancellationToken);
            }
#pragma warning disable CA1031 // Mail hatası yanıtı değiştirmemeli (e-posta varlığı sızmasın); loglanır.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                logger.LogError(ex, "Şifre sıfırlama maili gönderilemedi (kullanıcı {UserId}).", user.Id);
            }
        }
    }
}

public sealed class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator() => RuleFor(x => x.Email).ValidEmail();
}
