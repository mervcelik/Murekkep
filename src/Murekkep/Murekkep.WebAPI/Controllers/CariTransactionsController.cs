using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.CariTransactions.Commands.CreateCariTransaction;
using Murekkep.Application.Features.CariTransactions.Commands.DeleteCariTransaction;
using Murekkep.Application.Features.CariTransactions.Commands.UpdateCariTransaction;
using Murekkep.Application.Features.CariTransactions.Models;
using Murekkep.Application.Features.CariTransactions.Queries.GetCariTransactionById;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>
/// Elle girilen cari hareketler (01-PROJE-TANIMI.md §5). Listeleme ve bakiye cari altındadır
/// (<c>/cariler/{id}/transactions</c>, <c>/cariler/{id}/balance</c>). Faturaya bağlı hareket burada okunur ama değiştirilemez.
/// </summary>
[Route("api/v{version:apiVersion}/transactions")]
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
public sealed class CariTransactionsController : ApiControllerBase
{
    [HttpGet("{id:guid}")]
    public Task<CariTransactionDto> GetById(Guid id, CancellationToken cancellationToken) =>
        Mediator.Send(new GetCariTransactionByIdQuery(id), cancellationToken);

    [HttpPost]
    public async Task<ActionResult<CariTransactionDto>> Create(CariTransactionRequest r, CancellationToken cancellationToken)
    {
        var transaction = await Mediator.Send(new CreateCariTransactionCommand(
            r.CariId, r.Type, r.Date, r.DueDate, r.DocumentNo, r.Description, r.Amount, r.PaymentMethod, r.Instrument),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = transaction.Id, version = "1" }, transaction);
    }

    [HttpPut("{id:guid}")]
    public Task<CariTransactionDto> Update(Guid id, CariTransactionRequest r, CancellationToken cancellationToken) =>
        Mediator.Send(new UpdateCariTransactionCommand(
            id, r.CariId, r.Type, r.Date, r.DueDate, r.DocumentNo, r.Description, r.Amount, r.PaymentMethod, r.Instrument),
            cancellationToken);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteCariTransactionCommand(id), cancellationToken);
        return NoContent();
    }
}
