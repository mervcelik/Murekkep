using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Commands.SendInvoiceMail;

/// <summary>
/// Fatura mailini kuyruğa alır; ek faturaya yüklenmiş resmi PDF'tir (K-024). Gönderim arka planda yapılır, sonuç
/// gönderim kaydından izlenir.
/// </summary>
public sealed record SendInvoiceMailCommand(Guid InvoiceId, IReadOnlyList<string> To, string Subject, string Body, bool BccSelf)
    : IRequest<MailLogDto>, IMailSendInput
{
    internal sealed class Handler(MailBusinessRules rules, MailSources sources, MailQueue queue)
        : IRequestHandler<SendInvoiceMailCommand, MailLogDto>
    {
        public async Task<MailLogDto> Handle(SendInvoiceMailCommand request, CancellationToken cancellationToken)
        {
            await rules.GetRequiredSettingsAsync(cancellationToken);
            var company = await rules.GetCompanyAsync(cancellationToken);
            var source = await sources.InvoiceAsync(company, request.InvoiceId, cancellationToken);
            return await queue.EnqueueAsync(MailKind.Invoice, request, source, cancellationToken);
        }
    }
}

public sealed class SendInvoiceMailCommandValidator : AbstractValidator<SendInvoiceMailCommand>
{
    public SendInvoiceMailCommandValidator() => Include(new MailSendValidator());
}

/// <summary>Gönderimi hazırlar, kaydeder ve arka plan işine verir (fatura ve ekstre ortak).</summary>
public sealed class MailQueue(MailBusinessRules rules, IMailLogRepository logs, IBackgroundJobs jobs)
{
    public async Task<MailLogDto> EnqueueAsync(MailKind kind, IMailSendInput input, MailSource source, CancellationToken cancellationToken)
    {
        var (subject, body) = rules.PrepareSend(Templates.MailPlaceholders.KindOf(kind), input, source.Values);
        await rules.EnsureDailyLimitAsync(cancellationToken);

        var log = new MailLog
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            Status = MailStatus.Queued,
            Recipients = string.Join(", ", input.To.Select(t => t.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)),
            BccSelf = input.BccSelf,
            Subject = subject,
            Body = body,
            InvoiceId = source.InvoiceId,
            CariId = source.CariId,
            Year = source.Year,
        };
        await logs.AddAsync(log, cancellationToken);
        await jobs.EnqueueMailAsync(log.Id, rules.CompanyId(), cancellationToken);

        // Testte (Inline) iş hemen çalışmış olur; güncel durumu dön.
        var current = await logs.GetAsync(l => l.Id == log.Id, enableTracking: false, cancellationToken: cancellationToken) ?? log;
        return MailBusinessRules.ToDto(current, source.InvoiceNo, source.CariTitle);
    }
}
