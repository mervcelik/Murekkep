using Murekkep.Domain.Enums;

namespace Murekkep.Application.Features.Mail.Models;

/// <summary>SMTP ayarları. Şifre hiç dönmez; sadece kayıtlı olup olmadığı (<see cref="HasPassword"/>).</summary>
public sealed record MailSettingsDto(
    string Host,
    int Port,
    MailSecurity Security,
    string? Username,
    bool HasPassword,
    string FromName,
    string FromAddress,
    bool BccSelfByDefault,
    bool IsConfigured,
    int DailyLimit,
    int RemainingToday);

public sealed record MailTemplateDto(
    MailTemplateKind Kind,
    string? Subject,
    string Body,
    bool IsDefault,
    IReadOnlyList<string> Placeholders);

/// <summary>Gönderim penceresinin dolu hali: şablon + imza bu kayıt için doldurulmuş, düzenlenebilir.</summary>
public sealed record MailDraftDto(
    IReadOnlyList<string> To,
    string Subject,
    string Body,
    string AttachmentName,
    bool BccSelfByDefault,
    string? FromAddress,
    bool IsConfigured,
    int RemainingToday,
    IReadOnlyList<string> Placeholders);

public sealed record MailLogDto(
    Guid Id,
    MailKind Kind,
    MailStatus Status,
    IReadOnlyList<string> To,
    bool BccSelf,
    string Subject,
    Guid? InvoiceId,
    string? InvoiceNo,
    Guid? CariId,
    string? CariTitle,
    int? Year,
    int Attempts,
    string? Error,
    DateTime CreatedAt,
    DateTime? SentAt);

/// <summary>SMTP ayarı girdisi (kaydetme ve test maili ortak).</summary>
public interface IMailSmtpInput
{
    string Host { get; }
    int Port { get; }
    MailSecurity Security { get; }
    string? Username { get; }

    /// <summary>Boşsa kayıtlı şifre korunur / kullanılır.</summary>
    string? Password { get; }

    string? FromName { get; }
    string FromAddress { get; }
}

/// <summary>Gönderim girdisi (fatura ve ekstre ortak).</summary>
public interface IMailSendInput
{
    IReadOnlyList<string> To { get; }
    string Subject { get; }
    string Body { get; }
    bool BccSelf { get; }
}
