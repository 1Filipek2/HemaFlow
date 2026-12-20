using HemaFlow.Application;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/blood-units")]
[Produces("application/json")]
public sealed class BloodUnitsController(BloodUnitService bloodUnits) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<BloodUnitResponse>> List([FromQuery] BloodUnitFilter filter, CancellationToken ct) =>
        bloodUnits.ListAsync(filter, ct);

    [HttpGet("{id:int}")]
    public Task<BloodUnitResponse> Get(int id, CancellationToken ct) =>
        bloodUnits.GetAsync(id, ct);
}