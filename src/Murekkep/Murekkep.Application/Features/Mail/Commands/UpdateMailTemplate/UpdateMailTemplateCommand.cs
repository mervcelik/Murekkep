using FluentValidation;
using MediatR;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Rules;
using Murekkep.Application.Features.Mail.Templates;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Commands.UpdateMailTemplate;

/// <summary>
/// Şablonu kaydeder. Bilinmeyen yer tutucu doğrulama hatasıdır (02-MIMARI.md §10); gövde temizlenmiş HTML olarak
/// saklanır (K-078).
/// </summary>
public sealed record UpdateMailTemplateCommand(MailTemplateKind Kind, string? Subject, string Body) : IRequest<MailTemplateDto>
{
    internal sealed class Handler(IMailTemplateRepository templates, IHtmlSanitizer sanitizer)
        : IRequestHandler<UpdateMailTemplateCommand, MailTemplateDto>
    {
        public async Task<MailTemplateDto> Handle(UpdateMailTemplateCommand request, CancellationToken cancellationToken)
        {
            var template = await templates.GetAsync(t => t.Kind == request.Kind, cancellationToken: cancellationToken);
            var isNew = template is null;
            template ??= new MailTemplate { Id = Guid.NewGuid(), Kind = request.Kind };
            template.Subject = request.Kind == MailTemplateKind.Signature ? null : request.Subject!.Trim();
            template.Body = sanitizer.Sanitize(request.Body);

            if (isNew) await templates.AddAsync(template, cancellationToken);
            else await templates.UpdateAsync(template, cancellationToken);

            return new MailTemplateDto(template.Kind, template.Subject, template.Body, false, MailPlaceholders.ForBody(template.Kind));
        }
    }
}

public sealed class UpdateMailTemplateCommandValidator : AbstractValidator<UpdateMailTemplateCommand>
{
    public UpdateMailTemplateCommandValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Subject)
            .NotEmpty().WithMessage("Konu girin.")
            .MaximumLength(MailTemplate.SubjectMaxLength)
            .Must((x, subject) => MailTemplateRenderer.Unknown(subject, MailPlaceholders.ForSubject(x.Kind)).Count == 0)
            .WithMessage((x, subject) => MailBusinessRules.UnknownMessage(MailTemplateRenderer.Unknown(subject, MailPlaceholders.ForSubject(x.Kind))))
            .When(x => x.Kind != MailTemplateKind.Signature);
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Metin boş olamaz.")
            .MaximumLength(MailTemplate.BodyMaxLength)
            .Must((x, body) => MailTemplateRenderer.Unknown(body, MailPlaceholders.ForBody(x.Kind)).Count == 0)
            .WithMessage((x, body) => MailBusinessRules.UnknownMessage(MailTemplateRenderer.Unknown(body, MailPlaceholders.ForBody(x.Kind))));
    }
}
