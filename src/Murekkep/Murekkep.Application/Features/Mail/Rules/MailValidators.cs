using FluentValidation;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Domain.Entities;

namespace Murekkep.Application.Features.Mail.Rules;

/// <summary>SMTP ayarı alanları (kaydetme ve test maili ortak).</summary>
public sealed class MailSmtpValidator : AbstractValidator<IMailSmtpInput>
{
    public MailSmtpValidator()
    {
        RuleFor(x => x.Host)
            .NotEmpty().WithMessage("SMTP sunucusunu girin.")
            .MaximumLength(MailSettings.HostMaxLength)
            .Matches("^[A-Za-z0-9]([A-Za-z0-9.-]*[A-Za-z0-9])?$")
            .WithMessage("Sadece sunucu adını girin (ör. smtp.gmail.com); http:// veya port yazmayın.");
        RuleFor(x => x.Port).InclusiveBetween(1, 65535).WithMessage("Port 1 ile 65535 arasında olmalı.");
        RuleFor(x => x.Security).IsInEnum();
        RuleFor(x => x.Username).MaximumLength(MailSettings.UsernameMaxLength);
        RuleFor(x => x.Password).MaximumLength(MailSettings.PasswordMaxLength);
        RuleFor(x => x.FromName).MaximumLength(MailSettings.FromNameMaxLength);
        RuleFor(x => x.FromAddress)
            .NotEmpty().WithMessage("Gönderen e-posta adresini girin.")
            .MaximumLength(MailSettings.FromAddressMaxLength)
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin.");
    }
}

/// <summary>Gönderim penceresi (fatura ve ekstre ortak).</summary>
public sealed class MailSendValidator : AbstractValidator<IMailSendInput>
{
    public MailSendValidator()
    {
        RuleFor(x => x.To)
            .NotEmpty().WithMessage("En az bir alıcı girin.")
            .Must(t => t.Count <= MailBusinessRules.MaxRecipients)
            .WithMessage($"En fazla {MailBusinessRules.MaxRecipients} alıcı girilebilir.");
        RuleForEach(x => x.To)
            .NotEmpty()
            .MaximumLength(MailSettings.FromAddressMaxLength)
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin: {PropertyValue}");
        RuleFor(x => x.Subject).NotEmpty().WithMessage("Konu girin.");
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Mail metni boş olamaz.")
            .MaximumLength(MailBusinessRules.SendBodyMaxLength);
    }
}
