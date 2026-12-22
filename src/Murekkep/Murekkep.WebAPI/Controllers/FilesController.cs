using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Files.Queries.GetStoredFile;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers;

/// <summary>Depodaki dosyalar (02-MIMARI.md §8). Statik yayın yok; kiracı kontrolüyle sadece buradan indirilir.</summary>
[Route("api/v{version:apiVersion}/files")]
[Authorize(Policy = AuthorizationPolicies.CompanyUser)]
public sealed class FilesController : ApiControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var file = await Mediator.Send(new GetStoredFileQuery(id), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
