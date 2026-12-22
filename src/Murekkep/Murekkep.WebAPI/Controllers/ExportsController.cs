using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Exports.Commands.StartStatementsZip;
using Murekkep.Application.Features.Exports.Models;
using Murekkep.Application.Features.Exports.Queries.GetExportJob;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>Arka planda hazırlanan dışa aktarmalar (02-MIMARI.md §9). Durum sorgulanır, hazır dosya <c>/files/{id}</c>'den inilir.</summary>
[Route("api/v{version:apiVersion}/exports")]
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
public sealed class ExportsController : ApiControllerBase
{
    /// <summary>Seçilen yılın tüm cari ekstreleri tek ZIP'te. 202 + iş durumu döner.</summary>
    [HttpPost("statements-zip")]
    public async Task<ActionResult<ExportJobDto>> StartStatementsZip(StatementsZipRequest r, CancellationToken cancellationToken)
    {
        var job = await Mediator.Send(new StartStatementsZipCommand(r.Year), cancellationToken);
        return AcceptedAtAction(nameof(Get), new { id = job.Id, version = "1" }, job);
    }

    [HttpGet("{id:guid}")]
    public Task<ExportJobDto> Get(Guid id, CancellationToken cancellationToken) =>
        Mediator.Send(new GetExportJobQuery(id), cancellationToken);
}
