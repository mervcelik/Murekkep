using Core.Application.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Reports.Models;
using Murekkep.Application.Features.Reports.Queries.CariBalanceReport;
using Murekkep.Application.Features.Reports.Queries.DueReport;
using Murekkep.Application.Features.Reports.Queries.InvoiceReport;
using Murekkep.Application.Features.Reports.Queries.MonthlyReport;
using Murekkep.Application.Features.Reports.Queries.UnitPriceSearch;
using Murekkep.Application.Features.Reports.Queries.VatReport;
using Murekkep.Application.Features.Statements.Models;
using Murekkep.Domain.Enums;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>
/// Raporlar (01-PROJE-TANIMI.md §9, K-070). Her uç <c>format=xlsx</c> ile Excel dosyası döner (K-071); Excel'de sayfalama
/// yoktur, filtrelenmiş satırların tamamı yazılır.
/// </summary>
[Route("api/v{version:apiVersion}/reports")]
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
[Produces("application/json", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "application/problem+json")]
public sealed class ReportsController : ApiControllerBase
{
    [HttpGet("cari-balances")]
    [ProducesResponseType<ReportListResponse<CariBalanceRow, CariBalanceSummary>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CariBalances(
        [FromQuery] DateOnly? asOf,
        [FromQuery] BalanceSide side = BalanceSide.All,
        [FromQuery] bool includeZero = false,
        [FromQuery] string? search = null,
        [FromQuery] string? format = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        IsExcel(format)
            ? FileResult(await Mediator.Send(new ExportCariBalanceReportQuery(asOf, side, includeZero, search), cancellationToken))
            : Ok(await Mediator.Send(new GetCariBalanceReportQuery(asOf, side, includeZero, search, page, pageSize), cancellationToken));

    [HttpGet("invoices")]
    [ProducesResponseType<ReportListResponse<InvoiceReportRow, InvoiceReportSummary>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Invoices(
        [FromQuery] InvoiceDirection direction,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] Guid? cariId = null,
        [FromQuery] InvoiceKind? kind = null,
        [FromQuery] string? format = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        IsExcel(format)
            ? FileResult(await Mediator.Send(new ExportInvoiceReportQuery(direction, from, to, cariId, kind), cancellationToken))
            : Ok(await Mediator.Send(new GetInvoiceReportQuery(direction, from, to, cariId, kind, page, pageSize), cancellationToken));

    [HttpGet("monthly")]
    [ProducesResponseType<MonthlyReport>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Monthly([FromQuery] int year, [FromQuery] string? format, CancellationToken cancellationToken) =>
        IsExcel(format)
            ? FileResult(await Mediator.Send(new ExportMonthlyReportQuery(year), cancellationToken))
            : Ok(await Mediator.Send(new GetMonthlyReportQuery(year), cancellationToken));

    [HttpGet("vat")]
    [ProducesResponseType<VatReport>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Vat([FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] string? format, CancellationToken cancellationToken) =>
        IsExcel(format)
            ? FileResult(await Mediator.Send(new ExportVatReportQuery(from, to), cancellationToken))
            : Ok(await Mediator.Send(new GetVatReportQuery(from, to), cancellationToken));

    [HttpGet("due")]
    [ProducesResponseType<ReportListResponse<DueReportRow, DueReportSummary>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Due(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] DueSide side = DueSide.All,
        [FromQuery] DueKind kind = DueKind.All,
        [FromQuery] Guid? cariId = null,
        [FromQuery] string? format = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        IsExcel(format)
            ? FileResult(await Mediator.Send(new ExportDueReportQuery(from, to, side, kind, cariId), cancellationToken))
            : Ok(await Mediator.Send(new GetDueReportQuery(from, to, side, kind, cariId, page, pageSize), cancellationToken));

    /// <summary>Birim fiyat arama (01-PROJE-TANIMI.md §9, K-072).</summary>
    [HttpGet("unit-prices")]
    [ProducesResponseType<ReportListResponse<UnitPriceRow, UnitPriceSummary>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UnitPrices(
        [FromQuery] string q,
        [FromQuery] InvoiceDirection? direction = null,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        [FromQuery] Guid? cariId = null,
        [FromQuery] string? format = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        IsExcel(format)
            ? FileResult(await Mediator.Send(new ExportUnitPricesQuery(q ?? string.Empty, direction, from, to, cariId), cancellationToken))
            : Ok(await Mediator.Send(new SearchUnitPricesQuery(q ?? string.Empty, direction, from, to, cariId, page, pageSize), cancellationToken));

    private static bool IsExcel(string? format) => string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase);

    private FileStreamResult FileResult(FileContent file) => File(file.Content, file.ContentType, file.FileName);
}
