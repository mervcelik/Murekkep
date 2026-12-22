using Core.Application.Requests;
using Core.Application.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Mail.Commands.ResetMailTemplate;
using Murekkep.Application.Features.Mail.Commands.SendTestMail;
using Murekkep.Application.Features.Mail.Commands.UpdateMailSettings;
using Murekkep.Application.Features.Mail.Commands.UpdateMailTemplate;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Queries.GetMailLogs;
using Murekkep.Application.Features.Mail.Queries.GetMailSettings;
using Murekkep.Application.Features.Mail.Queries.GetMailTemplates;
using Murekkep.Domain.Enums;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>Şirketin mail ayarları, şablonları ve gönderim geçmişi (01-PROJE-TANIMI.md §11). Şirket token'dan gelir.</summary>
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
public sealed class MailController : ApiControllerBase
{
    [HttpGet("settings")]
    public Task<MailSettingsDto> GetSettings(CancellationToken cancellationToken) =>
        Mediator.Send(new GetMailSettingsQuery(), cancellationToken);

    [HttpPut("settings")]
    public Task<MailSettingsDto> UpdateSettings(MailSettingsRequest r, CancellationToken cancellationToken) =>
        Mediator.Send(new UpdateMailSettingsCommand(r.Host, r.Port, r.Security, r.Username, r.Password, r.FromName, r.FromAddress,
            r.BccSelfByDefault), cancellationToken);

    /// <summary>Formdaki ayarlarla hemen test maili; hata → <c>422 MAIL_SEND_FAILED</c>.</summary>
    [HttpPost("settings/test")]
    public Task<MailLogDto> SendTest(MailTestRequest r, CancellationToken cancellationToken) =>
        Mediator.Send(new SendTestMailCommand(r.Host, r.Port, r.Security, r.Username, r.Password, r.FromName, r.FromAddress, r.To),
            cancellationToken);

    [HttpGet("templates")]
    public Task<IReadOnlyList<MailTemplateDto>> GetTemplates(CancellationToken cancellationToken) =>
        Mediator.Send(new GetMailTemplatesQuery(), cancellationToken);

    [HttpPut("templates/{kind}")]
    public Task<MailTemplateDto> UpdateTemplate(MailTemplateKind kind, MailTemplateRequest r, CancellationToken cancellationToken) =>
        Mediator.Send(new UpdateMailTemplateCommand(kind, r.Subject, r.Body), cancellationToken);

    /// <summary>Şablonu varsayılan metne döndürür.</summary>
    [HttpDelete("templates/{kind}")]
    public Task<MailTemplateDto> ResetTemplate(MailTemplateKind kind, CancellationToken cancellationToken) =>
        Mediator.Send(new ResetMailTemplateCommand(kind), cancellationToken);

    [HttpGet("logs")]
    public Task<GetListResponse<MailLogDto>> GetLogs(
        [FromQuery] MailKind? kind,
        [FromQuery] MailStatus? status,
        [FromQuery] Guid? invoiceId,
        [FromQuery] Guid? cariId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Mediator.Send(new GetMailLogsQuery(kind, status, invoiceId, cariId, page, pageSize), cancellationToken);
}
