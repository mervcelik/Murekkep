using Core.Application.Pipelines.Transaction;
using Core.Security.Hashing;
using FluentValidation;
using MediatR;
using Murekkep.Application.Common;
using Murekkep.Application.Features.Admin.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Admin.Commands.ResetUserPassword;

/// <summary>
/// Admin kullanıcıya yeni geçici şifre verir: tüm oturumlar düşer, ilk girişte şifre değiştirmek zorunlu (K-051).
/// </summary>
public sealed record ResetUserPasswordCommand(Guid Id, string TemporaryPassword) : IRequest, ITransactionalRequest
{
    public override string ToString() => $"ResetUserPasswordCommand {{ Id = {Id} }}";

    internal sealed class Handler(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IPasswordHasher passwordHasher,
        AdminBusinessRules rules,
        ISessionValidator sessionValidator,
        TimeProvider timeProvider) : IRequestHandler<ResetUserPasswordCommand>
    {
        public async Task Handle(ResetUserPasswordCommand request, CancellationToken cancellationToken)
        {
            var user = await rules.GetCompanyUserAsync(request.Id, cancellationToken);
            user.SetTemporaryPasswordByAdmin(passwordHasher.Hash(request.TemporaryPassword));
            await users.UpdateAsync(user, cancellationToken);

            await refreshTokens.RevokeAllForUserAsync(user.Id, timeProvider.GetUtcNow().UtcDateTime,
                RefreshTokenRevokeReasons.PasswordChanged, cancellationToken);
            sessionValidator.InvalidateUser(user.Id);
        }
    }
}

public sealed class ResetUserPasswordCommandValidator : AbstractValidator<ResetUserPasswordCommand>
{
    public ResetUserPasswordCommandValidator() => RuleFor(x => x.TemporaryPassword).StrongPassword();
}
