using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Companies.Commands.DeleteCompanyLogo;
using Murekkep.Application.Features.Companies.Commands.UpdateMyCompany;
using Murekkep.Application.Features.Companies.Commands.UploadCompanyLogo;
using Murekkep.Application.Features.Companies.Queries.GetCompanyLogo;
using Murekkep.Application.Features.Companies.Models;
using Murekkep.Application.Features.Companies.Queries.GetMyCompany;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>Şirket kullanıcısının kendi şirketi. Şirket kimliği token'dan gelir; rotada id yoktur.</summary>
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
public sealed class CompanyController : ApiControllerBase
{
    private const long LogoRequestLimit = UploadCompanyLogoCommand.MaxSize + 256 * 1024;

    [HttpGet]
    public Task<CompanyDto> Get(CancellationToken cancellationToken) =>
        Mediator.Send(new GetMyCompanyQuery(), cancellationToken);

    [HttpPut]
    public Task<CompanyDto> Update(CompanyInfoRequest r, CancellationToken cancellationToken) =>
        Mediator.Send(new UpdateMyCompanyCommand(r.Title, r.TaxNumber, r.TaxOffice, r.Address, r.City, r.District, r.Phone, r.Email),
            cancellationToken);

    /// <summary>Ekstre PDF'i için şirket logosu (K-068): PNG/JPG, en fazla 1 MB (multipart, alan adı <c>file</c>).</summary>
    [HttpPut("logo")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(LogoRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = LogoRequestLimit)]
    public async Task<CompanyDto> UploadLogo(IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return await Mediator.Send(new UploadCompanyLogoCommand(file.FileName, file.Length, content), cancellationToken);
    }

    [HttpGet("logo")]
    [Produces("image/png", "image/jpeg", "application/problem+json")]
    public async Task<IActionResult> GetLogo(CancellationToken cancellationToken)
    {
        var logo = await Mediator.Send(new GetCompanyLogoQuery(), cancellationToken);
        return File(logo.Content, logo.ContentType);
    }

    [HttpDelete("logo")]
    public async Task<IActionResult> DeleteLogo(CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteCompanyLogoCommand(), cancellationToken);
        return NoContent();
    }
}
