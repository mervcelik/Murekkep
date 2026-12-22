using Core.Application.Requests;
using Core.Application.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Murekkep.Application.Features.Invoices.Commands.AddInvoiceNote;
using Murekkep.Application.Features.Invoices.Commands.CreateInvoice;
using Murekkep.Application.Features.Invoices.Commands.DeleteInvoice;
using Murekkep.Application.Features.Invoices.Commands.DeleteInvoiceNote;
using Murekkep.Application.Features.Invoices.Commands.DeleteOfficialPdf;
using Murekkep.Application.Features.Invoices.Commands.UpdateInvoice;
using Murekkep.Application.Features.Invoices.Commands.UploadOfficialPdf;
using Murekkep.Application.Features.Invoices.Models;
using Murekkep.Application.Features.Invoices.Queries.GetInvoiceById;
using Murekkep.Application.Features.Invoices.Queries.GetInvoiceList;
using Murekkep.Application.Features.Invoices.Queries.GetOfficialPdf;
using Murekkep.Application.Features.Mail.Commands.SendInvoiceMail;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Queries.GetInvoiceMailDraft;
using Murekkep.Domain.Enums;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>Alış/satış faturaları (01-PROJE-TANIMI.md §6). Sadece kullanıcının kendi şirketinin faturaları görünür.</summary>
[Route("api/v{version:apiVersion}/invoices")]
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
public sealed class InvoicesController : ApiControllerBase
{
    /// <summary>Resmi PDF isteğinin gövde sınırı: 10 MB dosya + multipart başlıkları. Üstü Kestrel'de 413 olur.</summary>
    private const long OfficialPdfRequestLimit = UploadOfficialPdfCommand.MaxSize + 1024 * 1024;

    [HttpGet]
    public Task<GetListResponse<InvoiceListItemDto>> GetList(
        [FromQuery] InvoiceDirection? direction,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] Guid? cariId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Mediator.Send(new GetInvoiceListQuery(direction, from, to, cariId, search, page, pageSize), cancellationToken);

    [HttpGet("{id:guid}")]
    public Task<InvoiceDto> GetById(Guid id, CancellationToken cancellationToken) =>
        Mediator.Send(new GetInvoiceByIdQuery(id), cancellationToken);

    [HttpPost]
    public async Task<ActionResult<InvoiceDto>> Create(InvoiceRequest r, CancellationToken cancellationToken)
    {
        var invoice = await Mediator.Send(
            new CreateInvoiceCommand(r.CariId, r.Direction, r.Kind, r.InvoiceNo, r.Ettn, r.InvoiceDate, r.DueDate,
                r.WithholdingTenths, r.Lines ?? [], r.Source ?? InvoiceSource.Manual, r.NewCari), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = invoice.Id, version = "1" }, invoice);
    }

    [HttpPut("{id:guid}")]
    public Task<InvoiceDto> Update(Guid id, InvoiceRequest r, CancellationToken cancellationToken) =>
        Mediator.Send(new UpdateInvoiceCommand(id, r.CariId, r.Direction, r.Kind, r.InvoiceNo, r.Ettn, r.InvoiceDate,
            r.DueDate, r.WithholdingTenths, r.Lines ?? []), cancellationToken);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteInvoiceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/notes")]
    public async Task<ActionResult<InvoiceNoteDto>> AddNote(Guid id, InvoiceNoteRequest r, CancellationToken cancellationToken)
    {
        var note = await Mediator.Send(new AddInvoiceNoteCommand(id, r.Text), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, note);
    }

    [HttpDelete("{id:guid}/notes/{noteId:guid}")]
    public async Task<IActionResult> DeleteNote(Guid id, Guid noteId, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteInvoiceNoteCommand(id, noteId), cancellationToken);
        return NoContent();
    }

    /// <summary>Resmi PDF yükle/değiştir (multipart, alan adı <c>file</c>).</summary>
    [HttpPut("{id:guid}/official-pdf")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(OfficialPdfRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = OfficialPdfRequestLimit)]
    public async Task<OfficialPdfDto> UploadOfficialPdf(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return await Mediator.Send(new UploadOfficialPdfCommand(id, file.FileName, file.Length, content), cancellationToken);
    }

    [HttpGet("{id:guid}/official-pdf")]
    [Produces("application/pdf", "application/problem+json")]
    public async Task<IActionResult> DownloadOfficialPdf(Guid id, [FromQuery] bool inline = false, CancellationToken cancellationToken = default)
    {
        var pdf = await Mediator.Send(new GetOfficialPdfQuery(id), cancellationToken);
        if (!inline) return File(pdf.Content, pdf.ContentType, pdf.FileName);

        // Tarayıcıda görüntüleme: dosya adı yine bildirilir, indirme zorlanmaz.
        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(pdf.FileName);
        Response.Headers.ContentDisposition = disposition.ToString();
        return File(pdf.Content, pdf.ContentType);
    }

    [HttpDelete("{id:guid}/official-pdf")]
    public async Task<IActionResult> DeleteOfficialPdf(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteOfficialPdfCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Fatura mailinin taslağı (alıcı, konu, metin). Resmi PDF yoksa <c>422 OFFICIAL_PDF_REQUIRED</c>.</summary>
    [HttpGet("{id:guid}/mail-draft")]
    public Task<MailDraftDto> GetMailDraft(Guid id, CancellationToken cancellationToken) =>
        Mediator.Send(new GetInvoiceMailDraftQuery(id), cancellationToken);

    /// <summary>Fatura mailini kuyruğa alır; ek resmi PDF'tir (K-024). Durum dönen gönderim kaydından izlenir.</summary>
    [HttpPost("{id:guid}/send-mail")]
    public async Task<IActionResult> SendMail(Guid id, SendMailRequest r, CancellationToken cancellationToken)
    {
        var log = await Mediator.Send(new SendInvoiceMailCommand(id, r.To ?? [], r.Subject, r.Body, r.BccSelf), cancellationToken);
        return Accepted(log);
    }
}
