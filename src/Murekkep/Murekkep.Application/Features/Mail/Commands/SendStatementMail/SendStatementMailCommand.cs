using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Mail.Commands.SendInvoiceMail;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Application.Features.Statements.Services;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Commands.SendStatementMail;

/// <summary>Carinin yıllık ekstresini PDF ekiyle mail atar (kuyruğa alır).</summary>
public sealed record SendStatementMailCommand(Guid CariId, int Year, IReadOnlyList<string> To, string Subject, string Body, bool BccSelf)
    : IRequest<MailLogDto>, IMailSendInput
{
    internal sealed class Handler(MailBusinessRules rules, MailSources sources, MailQueue queue)
        : IRequestHandler<SendStatementMailCommand, MailLogDto>
    {
        public async Task<MailLogDto> Handle(SendStatementMailCommand request, CancellationToken cancellationToken)
        {
            await rules.GetRequiredSettingsAsync(cancellationToken);
            var company = await rules.GetCompanyAsync(cancellationToken);
            var source = await sources.StatementAsync(company, request.CariId, request.Year, cancellationToken);
            return await queue.EnqueueAsync(MailKind.Statement, request, source, cancellationToken);
        }
    }
}

public sealed class SendStatementMailCommandValidator : AbstractValidator<SendStatementMailCommand>
{
    public SendStatementMailCommandValidator(StatementService statements)
    {
        Include(new MailSendValidator());
        RuleFor(x => x.Year)
            .InclusiveBetween(StatementService.MinYear, statements.MaxYear)
            .WithMessage($"Yıl {StatementService.MinYear} ile {statements.MaxYear} arasında olmalı.");
    }
}
