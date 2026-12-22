using Core.Security.Hashing;
using MediatR;
using Microsoft.Extensions.Logging;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Auth.Commands.SeedSystemAdmin;

/// <summary>
/// İlk SystemAdmin hesabını oluşturur (bilgiler ortam değişkeninden: <c>SystemAdmin__Email</c>,
/// <c>SystemAdmin__Password</c>). Hesap zaten varsa dokunmaz; şifre de değiştirilmez.
/// </summary>
public sealed record SeedSystemAdminCommand(string Email, string Password, string FullName = "Sistem Yöneticisi") : IRequest<bool>
{
    public override string ToString() => $"SeedSystemAdminCommand {{ Email = {Email} }}";

    internal sealed class Handler(IUserRepository users, IPasswordHasher passwordHasher, ILogger<SeedSystemAdminCommand> logger)
        : IRequestHandler<SeedSystemAdminCommand, bool>
    {
        public async Task<bool> Handle(SeedSystemAdminCommand request, CancellationToken cancellationToken)
        {
            var normalized = User.NormalizeEmail(request.Email);
            if (await users.AnyAsync(u => u.NormalizedEmail == normalized, cancellationToken: cancellationToken))
                return false;

            if (await users.AnyAsync(u => u.Role == Role.SystemAdmin, cancellationToken: cancellationToken))
                logger.LogWarning("Başka bir SystemAdmin hesabı zaten var; {Email} ayrıca ekleniyor.", request.Email);

            await users.AddAsync(User.CreateSystemAdmin(request.FullName, request.Email, passwordHasher.Hash(request.Password)), cancellationToken);
            logger.LogInformation("SystemAdmin hesabı oluşturuldu: {Email}", request.Email);
            return true;
        }
    }
}
