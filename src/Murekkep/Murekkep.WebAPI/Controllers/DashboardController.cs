using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Dashboard.Models;
using Murekkep.Application.Features.Dashboard.Queries.GetDashboardSummary;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>Muhasebe ana ekranı (01-PROJE-TANIMI.md §3.2).</summary>
[Route("api/v{version:apiVersion}/dashboard")]
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
public sealed class DashboardController : ApiControllerBase
{
    [HttpGet("summary")]
    public Task<DashboardSummaryDto> Summary(CancellationToken cancellationToken) =>
        Mediator.Send(new GetDashboardSummaryQuery(), cancellationToken);
}
