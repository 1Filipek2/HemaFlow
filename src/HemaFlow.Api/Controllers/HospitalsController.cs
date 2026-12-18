using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/hospitals")]
[Produces("application/json")]
public sealed class HospitalsController(HospitalService hospitals) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<HospitalResponse>> List(CancellationToken ct) => hospitals.ListAsync(ct);
}