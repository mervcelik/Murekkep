using Core.Application.Requests;
using Core.Application.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Murekkep.Application.Features.Admin.Commands.CreateCompany;
using Murekkep.Application.Features.Admin.Commands.CreateCompanyUser;
using Murekkep.Application.Features.Admin.Commands.SetCompanyActive;
using Murekkep.Application.Features.Admin.Commands.UpdateCompany;
using Murekkep.Application.Features.Admin.Models;
using Murekkep.Application.Features.Admin.Queries.GetCompanyById;
using Murekkep.Application.Features.Admin.Queries.GetCompanyList;
using Murekkep.Application.Features.Admin.Queries.GetCompanyUsers;
using Murekkep.WebAPI.Contracts;
using Murekkep.WebAPI.Security;

namespace Murekkep.WebAPI.Controllers.Admin;

/// <summary>Admin paneli: şirketler ve şirket kullanıcıları (01-PROJE-TANIMI.md §12).</summary>
[Route("api/v{version:apiVersion}/admin/companies")]
[Authorize(Policy = AuthorizationPolicies.SystemAdmin)]
public sealed class AdminCompaniesController : ApiControllerBase
{
    [HttpGet]
    public Task<GetListResponse<AdminCompanyListItemDto>> GetList(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Mediator.Send(new GetCompanyListQuery(search, isActive, page, pageSize), cancellationToken);

    [HttpPost]
    public async Task<ActionResult<AdminCompanyDto>> Create(CompanyInfoRequest r, CancellationToken cancellationToken)
    {
        var company = await Mediator.Send(
            new CreateCompanyCommand(r.Title, r.TaxNumber, r.TaxOffice, r.Address, r.City, r.District, r.Phone, r.Email), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = company.Id, version = "1" }, company);
    }

    [HttpGet("{id:guid}")]
    public Task<AdminCompanyDto> GetById(Guid id, CancellationToken cancellationToken) =>
        Mediator.Send(new GetCompanyByIdQuery(id), cancellationToken);

    [HttpPut("{id:guid}")]
    public Task<AdminCompanyDto> Update(Guid id, CompanyInfoRequest r, CancellationToken cancellationToken) =>
        Mediator.Send(new UpdateCompanyCommand(id, r.Title, r.TaxNumber, r.TaxOffice, r.Address, r.City, r.District, r.Phone, r.Email),
            cancellationToken);

    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new SetCompanyActiveCommand(id, false), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new SetCompanyActiveCommand(id, true), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/users")]
    public Task<GetListResponse<AdminUserDto>> GetUsers(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Mediator.Send(new GetCompanyUsersQuery(id, page, pageSize), cancellationToken);

    [HttpPost("{id:guid}/users")]
    public async Task<ActionResult<AdminUserDto>> CreateUser(Guid id, CreateCompanyUserRequest r, CancellationToken cancellationToken)
    {
        var user = await Mediator.Send(new CreateCompanyUserCommand(id, r.FullName, r.Email, r.TemporaryPassword), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, user);
    }
}
