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
    public Task<BloodEstablishmentResponse> Get(int id, CancellationToken ct) =>
        establishments.GetAsync(id, ct);
}