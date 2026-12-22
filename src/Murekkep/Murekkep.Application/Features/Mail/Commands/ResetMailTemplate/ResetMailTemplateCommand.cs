using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Templates;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Commands.ResetMailTemplate;

/// <summary>Şablonu varsayılan metne döndürür (kaydı siler).</summary>
public sealed record ResetMailTemplateCommand(MailTemplateKind Kind) : IRequest<MailTemplateDto>
{
    internal sealed class Handler(IMailTemplateRepository templates) : IRequestHandler<ResetMailTemplateCommand, MailTemplateDto>
    {
        public async Task<MailTemplateDto> Handle(ResetMailTemplateCommand request, CancellationToken cancellationToken)
        {
            var template = await templates.GetAsync(t => t.Kind == request.Kind, cancellationToken: cancellationToken);
            if (template is not null) await templates.DeleteAsync(template, permanent: true, cancellationToken);
            var (subject, body) = DefaultMailTemplates.For(request.Kind);
            return new MailTemplateDto(request.Kind, subject, body, true, MailPlaceholders.ForBody(request.Kind));
        }
    }
}

public sealed class ResetMailTemplateCommandValidator : AbstractValidator<ResetMailTemplateCommand>
{
    public ResetMailTemplateCommandValidator() => RuleFor(x => x.Kind).IsInEnum();
}
