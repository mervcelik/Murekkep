using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Murekkep.WebAPI.Controllers;

/// <summary>
/// Tüm API controller'larının temeli: <c>/api/v1/[controller]</c>. Controller'lar incedir,
/// sadece <see cref="Mediator"/>'a istek gönderir; doğrulama ve iş kuralları Application katmanındadır.
/// </summary>
[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/[controller]")]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    private ISender? _mediator;

    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();
}
