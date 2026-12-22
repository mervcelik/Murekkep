using MediatR;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Queries.GetMailSettings;

/// <summary>Şirketin SMTP ayarları. Kayıt yoksa boş form değerleri (<c>IsConfigured = false</c>); şifre hiç dönmez.</summary>
public sealed record GetMailSettingsQuery : IRequest<MailSettingsDto>
{
    internal sealed class Handler(MailBusinessRules rules) : IRequestHandler<GetMailSettingsQuery, MailSettingsDto>
    {
        public async Task<MailSettingsDto> Handle(GetMailSettingsQuery request, CancellationToken cancellationToken)
        {
            var settings = await rules.GetSettingsAsync(false, cancellationToken);
            var remaining = await rules.RemainingTodayAsync(cancellationToken);
            if (settings is not null) return ToDto(settings, remaining);

            var company = await rules.GetCompanyAsync(cancellationToken);
            return new MailSettingsDto(string.Empty, 587, MailSecurity.StartTls, null, false, company.Title, company.Email ?? string.Empty,
                false, false, MailBusinessRules.DailyLimit, remaining);
        }
    }

    public static MailSettingsDto ToDto(MailSettings s, int remaining) =>
        new(s.Host, s.Port, s.Security, s.Username, !string.IsNullOrEmpty(s.EncryptedPassword), s.FromName, s.FromAddress,
            s.BccSelfByDefault, true, MailBusinessRules.DailyLimit, remaining);
}
