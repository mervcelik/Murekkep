using Core.CrossCuttingConcerns.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;
using Murekkep.Application.Features.Mail.Constants;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Application.Features.Mail.Templates;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Commands.DeliverMail;

/// <summary>
/// Arka plan işi: kuyruktaki maili şirketin SMTP hesabıyla gönderir ve sonucu kayda yazar. Ek gönderim anında hazırlanır
/// (resmi PDF olduğu gibi; ekstre güncel hareketlerle). Dönüş: geçici hata ve deneme hakkı var → <c>true</c>
/// (iş tekrar denenmeli).
/// </summary>
public sealed record DeliverMailCommand(Guid MailLogId) : IRequest<bool>
{
    internal sealed class Handler(
        IMailLogRepository logs,
        MailBusinessRules rules,
        MailSources sources,
        ICompanyMailSender sender,
        TimeProvider timeProvider,
        ILogger<DeliverMailCommand> logger) : IRequestHandler<DeliverMailCommand, bool>
    {
        public async Task<bool> Handle(DeliverMailCommand request, CancellationToken cancellationToken)
        {
            var log = await logs.GetAsync(l => l.Id == request.MailLogId, cancellationToken: cancellationToken);
            if (log is null || log.Status is MailStatus.Sent or MailStatus.Failed) return false;

            log.Attempts++;
            try
            {
                await SendAsync(log, cancellationToken);
                log.Status = MailStatus.Sent;
                log.SentAt = timeProvider.GetUtcNow().UtcDateTime;
                log.Error = null;
            }
            catch (MailDeliveryException ex)
            {
                Fail(log, ex.Message, ex.IsTransient, ex);
            }
            catch (AppException ex)
            {
                Fail(log, ex.Message, transient: false, ex);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Fail(log, "Beklenmeyen bir hata oluştu.", transient: true, ex);
            }

            await logs.UpdateAsync(log, CancellationToken.None);
            return log.Status == MailStatus.Retrying;
        }

        private async Task SendAsync(MailLog log, CancellationToken cancellationToken)
        {
            var settings = await rules.GetSettingsAsync(false, cancellationToken)
                ?? throw new MailDeliveryException(MailErrors.SettingsRequiredMessage, isTransient: false);
            var smtp = rules.ToSmtp(settings);
            var company = await rules.GetCompanyAsync(cancellationToken);

            List<OutgoingAttachment> attachments = log.Kind switch
            {
                MailKind.Invoice => [await sources.OfficialPdfAsync(log.InvoiceId!.Value, cancellationToken)],
                MailKind.Statement => [await sources.StatementPdfAsync(company, log.CariId!.Value, log.Year!.Value, cancellationToken)],
                _ => [],
            };

            var logo = await sources.LogoAsync(company, cancellationToken);
            var logoHtml = logo is null
                ? string.Empty
                : $"<img src=\"cid:{MailSources.LogoContentId}\" alt=\"{MailTemplateRenderer.Encode(company.Title)}\" style=\"max-height:80px\">";
            var body = MailTemplateRenderer.RenderHtml(log.Body, new Dictionary<string, string>(),
                new Dictionary<string, string> { [MailPlaceholders.SirketLogo] = logoHtml });

            await sender.SendAsync(smtp, new OutgoingMail(
                MailBusinessRules.SplitAddresses(log.Recipients),
                log.BccSelf ? [settings.FromAddress] : [],
                log.Subject,
                body,
                attachments,
                logo is null ? [] : [logo]), cancellationToken);
        }

        private void Fail(MailLog log, string message, bool transient, Exception ex)
        {
            log.Error = message.Length <= MailLog.ErrorMaxLength ? message : message[..MailLog.ErrorMaxLength];
            log.Status = transient && log.Attempts < MailLog.MaxAttempts ? MailStatus.Retrying : MailStatus.Failed;
            logger.LogWarning(ex, "Mail gönderilemedi ({Attempt}. deneme, {Status}): {MailLogId}", log.Attempts, log.Status, log.Id);
        }
    }
}
