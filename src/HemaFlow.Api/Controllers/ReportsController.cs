using HemaFlow.Api.Auth;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Produces("application/json")]
[Authorize(Roles = Roles.LabTechnician)]
public sealed class ReportsController(ReportService reports) : ControllerBase
{
    [HttpGet("usage")]
    public Task<IReadOnlyList<MonthlyUsage>> GetUsage([FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        CancellationToken ct) =>
        reports.GetUsageAsync(from, to, ct);
}