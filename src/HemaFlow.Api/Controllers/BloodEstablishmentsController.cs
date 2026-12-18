using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/blood-establishments")]
[Produces("application/json")]
public sealed class BloodEstablishmentsController(BloodEstablishmentService establishments) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<BloodEstablishmentResponse>> List(CancellationToken ct) => establishments.ListAsync(ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BloodEstablishmentResponse>> Get(int id, CancellationToken ct) =>
        await establishments.GetAsync(id, ct) is { } establishment ? establishment : NotFound();
}