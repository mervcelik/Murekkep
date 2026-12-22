using System.Security.Cryptography;
using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.EntityFrameworkCore;
using Murekkep.Application.Common;
using Murekkep.Application.Features.Mail.Constants;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Templates;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Application.Services.Repositories;
using Murekkep.Domain.Entities;
using Murekkep.Domain.Enums;
using ValidationException = Core.CrossCuttingConcerns.Exceptions.ValidationException;

namespace Murekkep.Application.Features.Mail.Rules;

/// <summary>Mail iş kuralları: kiracı, SMTP ayarı, günlük sınır (K-079), şablon ve gönderim hazırlığı.</summary>
public sealed class MailBusinessRules(
    ICurrentUser currentUser,
    ICompanyRepository companies,
    IMailSettingsRepository settingsRepository,
    IMailTemplateRepository templates,
    IMailLogRepository logs,
    ISecretProtector protector,
    IHtmlSanitizer sanitizer,
    TimeProvider timeProvider)
{
    /// <summary>Şirket başına günlük gönderim sınırı (K-079; kodda sabit). Test mailleri de sayılır.</summary>
    public const int DailyLimit = 200;

    public const int MaxRecipients = 10;
    public const int SendBodyMaxLength = 200_000;

    public Guid CompanyId() =>
        currentUser.CompanyId ?? throw new AuthorizationException("Bu işlem sadece şirket kullanıcıları içindir.", "TENANT_REQUIRED");

    public async Task<Company> GetCompanyAsync(CancellationToken cancellationToken)
    {
        var companyId = CompanyId();
        return await companies.GetAsync(c => c.Id == companyId, enableTracking: false, cancellationToken: cancellationToken)
            ?? throw new NotFoundException("Şirket bulunamadı.");
    }

    public Task<MailSettings?> GetSettingsAsync(bool tracking, CancellationToken cancellationToken) =>
        settingsRepository.GetAsync(_ => true, enableTracking: tracking, cancellationToken: cancellationToken);

    public async Task<MailSettings> GetRequiredSettingsAsync(CancellationToken cancellationToken) =>
        await GetSettingsAsync(false, cancellationToken)
        ?? throw new BusinessException(MailErrors.SettingsRequired, MailErrors.SettingsRequiredMessage, MailErrors.UnprocessableStatus);

    public async Task<int> RemainingTodayAsync(CancellationToken cancellationToken)
    {
        var since = BusinessCalendar.StartOfTodayUtc(timeProvider);
        var sent = await logs.Query().CountAsync(l => l.CreatedAt >= since, cancellationToken);
        return Math.Max(0, DailyLimit - sent);
    }

    public async Task EnsureDailyLimitAsync(CancellationToken cancellationToken)
    {
        if (await RemainingTodayAsync(cancellationToken) <= 0)
            throw new BusinessException(MailErrors.DailyLimit,
                $"Bugünkü gönderim sınırına ulaşıldı (günde {DailyLimit} mail). Yarın tekrar deneyin.",
                MailErrors.TooManyRequestsStatus);
    }

    /// <summary>Kayıtlı ayardan gönderim hesabı; şifre çözülür.</summary>
    public CompanySmtp ToSmtp(MailSettings settings) =>
        new(settings.Host, settings.Port, settings.Security, settings.Username, Decrypt(settings.EncryptedPassword),
            settings.FromName, settings.FromAddress);

    /// <summary>Formdaki ayarlar; şifre boşsa kayıtlı şifre kullanılır.</summary>
    public CompanySmtp ToSmtp(IMailSmtpInput input, MailSettings? stored, string companyTitle) =>
        new(input.Host.Trim(), input.Port, input.Security, Blank(input.Username),
            string.IsNullOrEmpty(input.Password) ? Decrypt(stored?.EncryptedPassword) : input.Password,
            Blank(input.FromName) ?? companyTitle, input.FromAddress.Trim());

    public string? Encrypt(string? password) => string.IsNullOrEmpty(password) ? null : protector.Protect(password);

    private string? Decrypt(string? encrypted)
    {
        if (string.IsNullOrEmpty(encrypted)) return null;
        try
        {
            return protector.Unprotect(encrypted);
        }
        catch (CryptographicException)
        {
            // Data Protection anahtarları kaybolduysa (02-MIMARI.md §10) şifre yeniden girilmelidir.
            throw new BusinessException(MailErrors.PasswordUnreadable,
                "Kayıtlı SMTP şifresi okunamadı. Lütfen SMTP ayarlarında şifreyi yeniden girin.",
                MailErrors.UnprocessableStatus);
        }
    }

    /// <summary>Şirketin şablonu, kayıt yoksa varsayılan.</summary>
    public async Task<(string? Subject, string Body, bool IsDefault)> GetTemplateAsync(MailTemplateKind kind, CancellationToken cancellationToken)
    {
        var stored = await templates.GetAsync(t => t.Kind == kind, enableTracking: false, cancellationToken: cancellationToken);
        if (stored is not null) return (stored.Subject, stored.Body, false);
        var (subject, body) = DefaultMailTemplates.For(kind);
        return (subject, body, true);
    }

    /// <summary>Pencere için taslak: şablon + imza doldurulur; logo yer tutucusu gönderime kadar kalır.</summary>
    public async Task<(string Subject, string Body)> BuildDraftAsync(MailTemplateKind kind, IReadOnlyDictionary<string, string> values,
        CancellationToken cancellationToken)
    {
        var template = await GetTemplateAsync(kind, cancellationToken);
        var signature = await GetTemplateAsync(MailTemplateKind.Signature, cancellationToken);
        var subject = MailTemplateRenderer.RenderText(template.Subject ?? string.Empty, values);
        var body = MailTemplateRenderer.RenderHtml(template.Body, values) + MailTemplateRenderer.RenderHtml(signature.Body, values);
        return (subject, body);
    }

    /// <summary>
    /// Penceredeki (düzenlenmiş) konu ve gövde: kalan yer tutucular doldurulur, bilinmeyen yer tutucu doğrulama hatasıdır,
    /// gövde temizlenir (sanitize).
    /// </summary>
    public (string Subject, string Body) PrepareSend(MailTemplateKind kind, IMailSendInput input, IReadOnlyDictionary<string, string> values)
    {
        var errors = new Dictionary<string, string[]>();
        var unknownSubject = MailTemplateRenderer.Unknown(input.Subject, MailPlaceholders.ForSubject(kind));
        if (unknownSubject.Count > 0) errors["subject"] = [UnknownMessage(unknownSubject)];
        var unknownBody = MailTemplateRenderer.Unknown(input.Body, MailPlaceholders.ForBody(kind));
        if (unknownBody.Count > 0) errors["body"] = [UnknownMessage(unknownBody)];

        var subject = MailTemplateRenderer.RenderText(input.Subject, values);
        if (subject.Length > MailLog.SubjectMaxLength) errors["subject"] = [$"Konu en fazla {MailLog.SubjectMaxLength} karakter olabilir."];
        if (errors.Count > 0) throw new ValidationException(errors);

        var body = sanitizer.Sanitize(MailTemplateRenderer.RenderHtml(input.Body, values));
        return (subject, body);
    }

    public static string UnknownMessage(IReadOnlyList<string> unknown) =>
        $"Bilinmeyen yer tutucu: {string.Join(", ", unknown.Select(u => "{{" + u + "}}"))}.";

    public static IReadOnlyList<string> SplitAddresses(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static MailLogDto ToDto(MailLog log, string? invoiceNo = null, string? cariTitle = null) =>
        new(log.Id, log.Kind, log.Status, SplitAddresses(log.Recipients), log.BccSelf, log.Subject, log.InvoiceId, invoiceNo,
            log.CariId, cariTitle, log.Year, log.Attempts, log.Error, log.CreatedAt, log.SentAt);

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
