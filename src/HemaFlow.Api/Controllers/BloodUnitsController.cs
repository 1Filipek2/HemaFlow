using HemaFlow.Api.Auth;
using HemaFlow.Application;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/blood-units")]
[Produces("application/json")]
[Authorize(Roles = Roles.LabTechnician)]
public sealed class BloodUnitsController(BloodUnitService bloodUnits, ChangeHistoryService history) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<BloodUnitResponse>> List([FromQuery] BloodUnitFilter filter, CancellationToken ct) =>
        bloodUnits.ListAsync(filter, ct);

    [HttpGet("{id:int}")]
    public Task<BloodUnitResponse> Get(int id, CancellationToken ct) =>
        bloodUnits.GetAsync(id, ct);

    [HttpGet("{id:int}/history")]
    public Task<PagedResult<ChangeEntryResponse>> History(int id, [FromQuery] Paging paging, CancellationToken ct) =>
        history.ForBloodUnitAsync(id, paging, ct);

    [HttpPost("{id:int}/discard")]
    public Task<BloodUnitResponse> Discard(int id, DiscardBloodUnitRequest request, CancellationToken ct) =>
        bloodUnits.DiscardAsync(id, request, ct);
}