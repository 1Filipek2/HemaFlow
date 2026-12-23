using HemaFlow.Api.Auth;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/stock-availability")]
[Produces("application/json")]
[Authorize(Roles = Roles.Hospital)]
public sealed class StockAvailabilityController(StockAvailabilityService stockAvailability) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<StockAvailability>> List(CancellationToken ct) => stockAvailability.ListAsync(ct);
}