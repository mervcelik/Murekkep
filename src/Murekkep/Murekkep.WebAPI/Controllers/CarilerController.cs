using Core.Application.Requests;
using Core.Application.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Cariler.Commands.CreateCari;
using Murekkep.Application.Features.Cariler.Commands.DeleteCari;
using Murekkep.Application.Features.Cariler.Commands.SetCariActive;
using Murekkep.Application.Features.Cariler.Commands.UpdateCari;
using Murekkep.Application.Features.Cariler.Models;
using Murekkep.Application.Features.Cariler.Queries.GetCariById;
using Murekkep.Application.Features.Cariler.Queries.GetCariList;
using Murekkep.Application.Features.CariTransactions.Models;
using Murekkep.Application.Features.CariTransactions.Queries.GetCariBalance;
using Murekkep.Application.Features.CariTransactions.Queries.GetCariTransactionList;
using Murekkep.Application.Features.Mail.Commands.SendStatementMail;
using Murekkep.Application.Features.Mail.Models;
using Murekkep.Application.Features.Mail.Queries.GetStatementMailDraft;
using Murekkep.Application.Features.Statements.Queries.GetCariStatement;
using Murekkep.Application.Features.Statements.Queries.GetCariStatementExcel;
using Murekkep.Application.Features.Statements.Queries.GetCariStatementPdf;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>Cari kartlar (01-PROJE-TANIMI.md §4). Sadece kullanıcının kendi şirketinin carileri görünür.</summary>
[Route("api/v{version:apiVersion}/cariler")]
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
public sealed class CarilerController : ApiControllerBase
{
    [HttpGet]
    public Task<GetListResponse<CariListItemDto>> GetList(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Mediator.Send(new GetCariListQuery(search, isActive, page, pageSize), cancellationToken);

    /// <summary>
    /// Carinin yıllık ekstresi (01-PROJE-TANIMI.md §8): <c>format=pdf</c> PDF, <c>format=xlsx</c> Excel dosyası, aksi halde JSON.
    /// </summary>
    [HttpGet("{id:guid}/statement")]
    [Produces("application/json", "application/pdf", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "application/problem+json")]
    public async Task<IActionResult> GetStatement(Guid id, [FromQuery] int year, [FromQuery] string? format, CancellationToken cancellationToken)
    {
        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            var pdf = await Mediator.Send(new GetCariStatementPdfQuery(id, year), cancellationToken);
            return File(pdf.Content, pdf.ContentType, pdf.FileName);
        }

        if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            var xlsx = await Mediator.Send(new GetCariStatementExcelQuery(id, year), cancellationToken);
            return File(xlsx.Content, xlsx.ContentType, xlsx.FileName);
        }

        return Ok(await Mediator.Send(new GetCariStatementQuery(id, year), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public Task<CariDto> GetById(Guid id, CancellationToken cancellationToken) =>
        Mediator.Send(new GetCariByIdQuery(id), cancellationToken);

    [HttpPost]
    public async Task<ActionResult<CariDto>> Create(CariRequest r, CancellationToken cancellationToken)
    {
        var cari = await Mediator.Send(
            new CreateCariCommand(r.Title, r.TaxNumber, r.TaxOffice, r.Email, r.Phone, r.Address, r.City, r.District,
                r.ContactPerson, r.Note), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = cari.Id, version = "1" }, cari);
    }

    [HttpPut("{id:guid}")]
    public Task<CariDto> Update(Guid id, CariRequest r, CancellationToken cancellationToken) =>
        Mediator.Send(new UpdateCariCommand(id, r.Title, r.TaxNumber, r.TaxOffice, r.Email, r.Phone, r.Address, r.City,
            r.District, r.ContactPerson, r.Note), cancellationToken);

    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new SetCariActiveCommand(id, false), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new SetCariActiveCommand(id, true), cancellationToken);
        return NoContent();
    }

    /// <summary>Carinin hareketleri yürüyen bakiyeyle (<c>descending=true</c>: en yeni üstte).</summary>
    [HttpGet("{id:guid}/transactions")]
    public Task<GetListResponse<CariTransactionListItemDto>> GetTransactions(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        [FromQuery] bool descending = false,
        CancellationToken cancellationToken = default) =>
        Mediator.Send(new GetCariTransactionListQuery(id, page, pageSize, descending), cancellationToken);

    /// <summary>Bakiye; <c>asOf</c> verilirse o gün dahil o tarihe kadar.</summary>
    [HttpGet("{id:guid}/balance")]
    public Task<CariBalanceDto> GetBalance(Guid id, [FromQuery] DateOnly? asOf, CancellationToken cancellationToken) =>
        Mediator.Send(new GetCariBalanceQuery(id, asOf), cancellationToken);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteCariCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Ekstre mailinin taslağı.</summary>
    [HttpGet("{id:guid}/statement/mail-draft")]
    public Task<MailDraftDto> GetStatementMailDraft(Guid id, [FromQuery] int year, CancellationToken cancellationToken) =>
        Mediator.Send(new GetStatementMailDraftQuery(id, year), cancellationToken);

    /// <summary>Ekstreyi PDF ekiyle mail atar (kuyruğa alır).</summary>
    [HttpPost("{id:guid}/statement/send-mail")]
    public async Task<IActionResult> SendStatementMail(Guid id, SendStatementMailRequest r, CancellationToken cancellationToken)
    {
        var log = await Mediator.Send(new SendStatementMailCommand(id, r.Year, r.To ?? [], r.Subject, r.Body, r.BccSelf), cancellationToken);
        return Accepted(log);
    }
}
