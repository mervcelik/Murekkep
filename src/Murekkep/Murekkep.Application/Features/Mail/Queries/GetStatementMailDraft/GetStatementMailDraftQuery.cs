using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Queries.GetInvoiceMailDraft;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Application.Features.Statements.Services;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Queries.GetStatementMailDraft;

/// <summary>Ekstre mailinin taslağı; ek gönderim anında üretilen ekstre PDF'idir.</summary>
public sealed record GetStatementMailDraftQuery(Guid CariId, int Year) : IRequest<MailDraftDto>
{
    internal sealed class Handler(MailBusinessRules rules, MailSources sources) : IRequestHandler<GetStatementMailDraftQuery, MailDraftDto>
    {
        public async Task<MailDraftDto> Handle(GetStatementMailDraftQuery request, CancellationToken cancellationToken)
        {
            var company = await rules.GetCompanyAsync(cancellationToken);
            var source = await sources.StatementAsync(company, request.CariId, request.Year, cancellationToken);
            return await DraftBuilder.BuildAsync(rules, MailTemplateKind.Statement, source, cancellationToken);
        }
    }
}

public sealed class GetStatementMailDraftQueryValidator : AbstractValidator<GetStatementMailDraftQuery>
{
    public GetStatementMailDraftQueryValidator(StatementService statements) =>
        RuleFor(x => x.Year)
            .InclusiveBetween(StatementService.MinYear, statements.MaxYear)
            .WithMessage($"Yıl {StatementService.MinYear} ile {statements.MaxYear} arasında olmalı.");
}
