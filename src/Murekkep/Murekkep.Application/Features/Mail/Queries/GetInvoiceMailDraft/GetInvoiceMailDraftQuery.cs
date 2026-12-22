using MediatR;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Application.Features.Mail.Templates;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Queries.GetInvoiceMailDraft;

/// <summary>Fatura mailinin taslağı: alıcı cari e-postası, şablon ve imza dolu. Resmi PDF yoksa <c>422 OFFICIAL_PDF_REQUIRED</c>.</summary>
public sealed record GetInvoiceMailDraftQuery(Guid InvoiceId) : IRequest<MailDraftDto>
{
    internal sealed class Handler(MailBusinessRules rules, MailSources sources) : IRequestHandler<GetInvoiceMailDraftQuery, MailDraftDto>
    {
        public async Task<MailDraftDto> Handle(GetInvoiceMailDraftQuery request, CancellationToken cancellationToken)
        {
            var company = await rules.GetCompanyAsync(cancellationToken);
            var source = await sources.InvoiceAsync(company, request.InvoiceId, cancellationToken);
            return await DraftBuilder.BuildAsync(rules, MailTemplateKind.Invoice, source, cancellationToken);
        }
    }
}

internal static class DraftBuilder
{
    public static async Task<MailDraftDto> BuildAsync(MailBusinessRules rules, MailTemplateKind kind, MailSource source,
        CancellationToken cancellationToken)
    {
        var (subject, body) = await rules.BuildDraftAsync(kind, source.Values, cancellationToken);
        var settings = await rules.GetSettingsAsync(false, cancellationToken);
        return new MailDraftDto(source.DefaultTo, subject, body, source.AttachmentName, settings?.BccSelfByDefault ?? false,
            settings?.FromAddress, settings is not null, await rules.RemainingTodayAsync(cancellationToken), MailPlaceholders.ForBody(kind));
    }
}
