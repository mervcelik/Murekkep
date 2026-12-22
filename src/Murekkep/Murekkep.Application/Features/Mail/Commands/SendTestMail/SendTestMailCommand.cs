using Core.CrossCuttingConcerns.Exceptions;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Murekkep.Application.Features.Mail.Constants;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Application.Features.Mail.Templates;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Commands.SendTestMail;

/// <summary>
/// Formdaki SMTP ayarlarıyla (kaydetmeden) hemen test maili gönderir; sonuç beklenir. Şifre boşsa kayıtlı şifre
/// kullanılır. Gönderim kaydına yazılır ve günlük sınıra sayılır. Hata → <c>422 MAIL_SEND_FAILED</c> + açıklama.
/// </summary>
public sealed record SendTestMailCommand(
    string Host,
    int Port,
    MailSecurity Security,
    string? Username,
    string? Password,
    string? FromName,
    string FromAddress,
    string To) : IRequest<MailLogDto>, IMailSmtpInput
{
    internal sealed class Handler(
        MailBusinessRules rules,
        IMailLogRepository logs,
        ICompanyMailSender sender,
        TimeProvider timeProvider,
        ILogger<SendTestMailCommand> logger) : IRequestHandler<SendTestMailCommand, MailLogDto>
    {
        public async Task<MailLogDto> Handle(SendTestMailCommand request, CancellationToken cancellationToken)
        {
            var company = await rules.GetCompanyAsync(cancellationToken);
            var stored = await rules.GetSettingsAsync(false, cancellationToken);
            var smtp = rules.ToSmtp(request, stored, company.Title);
            await rules.EnsureDailyLimitAsync(cancellationToken);

            const string subject = "Mürekkep test maili";
            var body = $"<p>Bu bir test mailidir. <strong>{MailTemplateRenderer.Encode(company.Title)}</strong> şirketinin " +
                       "SMTP ayarları çalışıyor.</p><p>Mürekkep</p>";
            var log = new MailLog
            {
                Id = Guid.NewGuid(),
                Kind = MailKind.Test,
                Recipients = request.To.Trim(),
                Subject = subject,
                Body = body,
                Attempts = 1,
            };

            try
            {
                await sender.SendAsync(smtp, new OutgoingMail([log.Recipients], [], subject, body, [], []), cancellationToken);
                log.Status = MailStatus.Sent;
                log.SentAt = timeProvider.GetUtcNow().UtcDateTime;
                await logs.AddAsync(log, cancellationToken);
                return MailBusinessRules.ToDto(log);
            }
            catch (MailDeliveryException ex)
            {
                logger.LogWarning(ex, "Test maili gönderilemedi: {Smtp}", smtp);
                log.Status = MailStatus.Failed;
                log.Error = Truncate(ex.Message, MailLog.ErrorMaxLength);
                await logs.AddAsync(log, CancellationToken.None);
                throw new BusinessException(MailErrors.SendFailed, ex.Message, MailErrors.UnprocessableStatus);
            }
        }

        private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
    }
}

public sealed class SendTestMailCommandValidator : AbstractValidator<SendTestMailCommand>
{
    public SendTestMailCommandValidator()
    {
        Include(new MailSmtpValidator());
        RuleFor(x => x.To)
            .NotEmpty().WithMessage("Test mailinin gideceği adresi girin.")
            .MaximumLength(MailSettings.FromAddressMaxLength)
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin.");
    }
}
