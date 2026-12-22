using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Imports.CariExcel;
using Murekkep.Application.Features.Imports.InvoiceXml;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>
/// Hızlı ekleme (01-PROJE-TANIMI.md §10): e-Arşiv/e-Fatura XML önizlemesi ve Excel ile cari aktarımı.
/// Önizleme uçları hiçbir kayıt oluşturmaz; XML'den fatura normal <c>POST /invoices</c> ile kaydedilir.
/// </summary>
[Route("api/v{version:apiVersion}/imports")]
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
public sealed class ImportsController : ApiControllerBase
{
    private const long XmlRequestLimit = PreviewInvoiceXmlCommand.MaxSize + 1024 * 1024;
    private const long ExcelRequestLimit = CariExcelColumns.MaxFileSize + 1024 * 1024;

    /// <summary>XML'i okur, kaydetmeden fatura taslağı döner (multipart, alan adı <c>file</c>).</summary>
    [HttpPost("invoice-xml/preview")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(XmlRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = XmlRequestLimit)]
    public async Task<InvoiceXmlPreviewDto> PreviewInvoiceXml(IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return await Mediator.Send(new PreviewInvoiceXmlCommand(file.FileName, file.Length, content), cancellationToken);
    }

    [HttpGet("cari-excel/template")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> CariExcelTemplate(CancellationToken cancellationToken)
    {
        var file = await Mediator.Send(new GetCariExcelTemplateQuery(), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>Excel'i okur, satırları hatalarıyla döner; kaydetmez (multipart, alan adı <c>file</c>).</summary>
    [HttpPost("cari-excel/preview")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelRequestLimit)]
    public async Task<CariExcelPreviewDto> PreviewCariExcel(IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return await Mediator.Send(new PreviewCariExcelCommand(file.FileName, file.Length, content), cancellationToken);
    }

    /// <summary>Onaylanan satırları kaydeder: hepsi ya da hiçbiri (K-076).</summary>
    [HttpPost("cari-excel/commit")]
    public Task<CariImportResultDto> CommitCariImport(CommitCariImportRequest request, CancellationToken cancellationToken) =>
        Mediator.Send(new CommitCariImportCommand(request.Rows ?? []), cancellationToken);
}
