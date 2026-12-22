using Core.Application.Pipelines.Transaction;
using Core.Security.Hashing;
using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Auth.Models;
using Murekkep.Application.Features.Auth.Rules;
using Murekkep.Application.Features.Auth.Services;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Auth.Commands.Login;

/// <param name="RememberMe">"Beni hatırla" (K-063): işaretsizse oturum tarayıcı kapanınca ve en geç 12 saatte biter.</param>
public sealed record LoginCommand(string Email, string Password, ClientType ClientType = ClientType.Web, bool RememberMe = false)
    : IRequest<AuthResult>, ITransactionalRequest
{
    public override string ToString() => $"LoginCommand {{ Email = {Email}, ClientType = {ClientType}, RememberMe = {RememberMe} }}";

    internal sealed class Handler(
        IUserRepository users,
        IPasswordHasher passwordHasher,
        AuthBusinessRules rules,
        AuthSessionIssuer sessions,
        TimeProvider timeProvider) : IRequestHandler<LoginCommand, AuthResult>
    {
        public async Task<AuthResult> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            var normalized = User.NormalizeEmail(request.Email);
            var user = await users.GetAsync(u => u.NormalizedEmail == normalized, cancellationToken: cancellationToken);

            var rehash = rules.EnsureCredentialsValid(user, request.Password);
            var company = await rules.EnsureCanSignInAsync(user!, cancellationToken);

            if (rehash) user!.PasswordHash = passwordHasher.Hash(request.Password);
            user!.LastLoginAt = timeProvider.GetUtcNow().UtcDateTime;
            await users.UpdateAsync(user, cancellationToken);

            return await sessions.IssueAsync(user, company, request.ClientType, request.RememberMe, cancellationToken: cancellationToken);
        }
    }
}

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("E-posta boş olamaz.").MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().WithMessage("Şifre boş olamaz.").MaximumLength(256);
        RuleFor(x => x.ClientType).IsInEnum();
    }
}
