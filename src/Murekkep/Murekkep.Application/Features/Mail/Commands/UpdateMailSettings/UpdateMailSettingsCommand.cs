using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Queries.GetMailSettings;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Commands.UpdateMailSettings;

/// <summary>
/// SMTP ayarlarını kaydeder (şirket başına bir kayıt). Şifre boş gelirse kayıtlı şifre korunur; kullanıcı adı silinirse
/// şifre de silinir. Şifre Data Protection ile şifrelenir.
/// </summary>
public sealed record UpdateMailSettingsCommand(
    string Host,
    int Port,
    MailSecurity Security,
    string? Username,
    string? Password,
    string? FromName,
    string FromAddress,
    bool BccSelfByDefault) : IRequest<MailSettingsDto>, IMailSmtpInput
{
    internal sealed class Handler(MailBusinessRules rules, IMailSettingsRepository repository)
        : IRequestHandler<UpdateMailSettingsCommand, MailSettingsDto>
    {
        public async Task<MailSettingsDto> Handle(UpdateMailSettingsCommand request, CancellationToken cancellationToken)
        {
            var company = await rules.GetCompanyAsync(cancellationToken);
            var settings = await rules.GetSettingsAsync(true, cancellationToken);
            var isNew = settings is null;
            settings ??= new MailSettings { Id = Guid.NewGuid() };

            settings.Host = request.Host.Trim();
            settings.Port = request.Port;
            settings.Security = request.Security;
            settings.Username = string.IsNullOrWhiteSpace(request.Username) ? null : request.Username.Trim();
            if (settings.Username is null) settings.EncryptedPassword = null;
            else if (!string.IsNullOrEmpty(request.Password)) settings.EncryptedPassword = rules.Encrypt(request.Password);
            settings.FromName = string.IsNullOrWhiteSpace(request.FromName) ? company.Title : request.FromName.Trim();
            settings.FromAddress = request.FromAddress.Trim();
            settings.BccSelfByDefault = request.BccSelfByDefault;

            if (isNew) await repository.AddAsync(settings, cancellationToken);
            else await repository.UpdateAsync(settings, cancellationToken);

            return GetMailSettingsQuery.ToDto(settings, await rules.RemainingTodayAsync(cancellationToken));
        }
    }
}

public sealed class UpdateMailSettingsCommandValidator : AbstractValidator<UpdateMailSettingsCommand>
{
    public UpdateMailSettingsCommandValidator() => Include(new MailSmtpValidator());
}
