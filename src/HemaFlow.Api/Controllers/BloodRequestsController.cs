using HemaFlow.Application;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/blood-requests")]
[Produces("application/json")]
public sealed class BloodRequestsController(BloodRequestService bloodRequests) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<BloodRequestResponse>> List([FromQuery] BloodRequestFilter filter, CancellationToken ct) =>
        bloodRequests.ListAsync(filter, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BloodRequestResponse>> Get(int id, CancellationToken ct) =>
        await bloodRequests.GetAsync(id, ct) is { } bloodRequest ? bloodRequest : NotFound();

    [HttpPost]
    public async Task<ActionResult<BloodRequestResponse>> Create(CreateBloodRequest request, CancellationToken ct)
    {
        var bloodRequest = await bloodRequests.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = bloodRequest.Id }, bloodRequest);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<BloodRequestResponse>> Update(int id, UpdateBloodRequest request,
        CancellationToken ct) =>
        await bloodRequests.UpdateAsync(id, request, ct) is { } bloodRequest ? bloodRequest : NotFound();
}