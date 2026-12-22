using MediatR;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Application.Features.Mail.Templates;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Queries.GetMailTemplates;

/// <summary>Fatura, ekstre ve imza şablonları; kaydedilmemiş olanlar varsayılan metinle döner.</summary>
public sealed record GetMailTemplatesQuery : IRequest<IReadOnlyList<MailTemplateDto>>
{
    internal sealed class Handler(MailBusinessRules rules) : IRequestHandler<GetMailTemplatesQuery, IReadOnlyList<MailTemplateDto>>
    {
        public async Task<IReadOnlyList<MailTemplateDto>> Handle(GetMailTemplatesQuery request, CancellationToken cancellationToken)
        {
            var result = new List<MailTemplateDto>();
            foreach (var kind in Enum.GetValues<MailTemplateKind>())
            {
                var (subject, body, isDefault) = await rules.GetTemplateAsync(kind, cancellationToken);
                result.Add(new MailTemplateDto(kind, subject, body, isDefault, MailPlaceholders.ForBody(kind)));
            }

            return result;
        }
    }
}
