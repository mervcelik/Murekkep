using Core.Application.Requests;
using Core.Application.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.CarryOvers.Commands.DeleteManualCarryOver;
using Murekkep.Application.Features.CarryOvers.Commands.RunCarryOver;
using Murekkep.Application.Features.CarryOvers.Commands.SetManualCarryOver;
using Murekkep.Application.Features.CarryOvers.Models;
using Murekkep.Application.Features.CarryOvers.Queries.GetCarryOverList;
using Murekkep.Application.Features.CarryOvers.Queries.GetCarryOverStatus;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>Dönem sonu devir (01-PROJE-TANIMI.md §7). Sadece kullanıcı tetikler (K-036); arka plan işi yok.</summary>
[Route("api/v{version:apiVersion}/carry-overs")]
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
public sealed class CarryOversController : ApiControllerBase
{
    /// <summary>Yılın devir durumu ve hatırlatma; <c>year</c> verilmezse bu yıl.</summary>
    [HttpGet("status")]
    public Task<CarryOverStatusDto> GetStatus([FromQuery] int? year, CancellationToken cancellationToken) =>
        Mediator.Send(new GetCarryOverStatusQuery(year), cancellationToken);

    [HttpGet]
    public Task<GetListResponse<CarryOverDto>> GetList(
        [FromQuery] int year,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Mediator.Send(new GetCarryOverListQuery(year, search, page, pageSize), cancellationToken);

    /// <summary>"Devir yap" ve "Yeniden hesapla" (sonraki yıllara zincirleme).</summary>
    [HttpPost("{year:int}/run")]
    public Task<RunCarryOverResultDto> Run(int year, RunCarryOverRequest? r, CancellationToken cancellationToken) =>
        Mediator.Send(new RunCarryOverCommand(year, r?.OverwriteManual ?? false), cancellationToken);

    /// <summary>Elle devir girer veya günceller (cari + yıl başına tek kayıt).</summary>
    [HttpPut("manual")]
    public Task<CarryOverDto> SetManual(ManualCarryOverRequest r, CancellationToken cancellationToken) =>
        Mediator.Send(new SetManualCarryOverCommand(r.CariId, r.Year, r.Amount, r.DebitCredit), cancellationToken);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteManual(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteManualCarryOverCommand(id), cancellationToken);
        return NoContent();
    }
}
