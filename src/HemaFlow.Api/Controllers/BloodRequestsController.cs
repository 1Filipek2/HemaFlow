using HemaFlow.Api.Auth;
using HemaFlow.Api.Http;
using HemaFlow.Application;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/blood-requests")]
[Produces("application/json")]
public sealed class BloodRequestsController(BloodRequestService bloodRequests, AllocationService allocation,
    ChangeHistoryService history) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<BloodRequestResponse>> List([FromQuery] BloodRequestFilter filter, CancellationToken ct) =>
        bloodRequests.ListAsync(filter, ct);

    [HttpGet("{id:int}")]
    public Task<BloodRequestResponse> Get(int id, CancellationToken ct) =>
        bloodRequests.GetAsync(id, ct);

    [HttpGet("{id:int}/history")]
    public Task<PagedResult<ChangeEntryResponse>> History(int id, [FromQuery] Paging paging, CancellationToken ct) =>
        history.ForBloodRequestAsync(id, paging, ct);

    [HttpPost]
    [Authorize(Roles = Roles.Hospital)]
    public async Task<ActionResult<BloodRequestResponse>> Create(CreateBloodRequest request, CancellationToken ct)
    {
        var bloodRequest = await bloodRequests.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = bloodRequest.Id }, bloodRequest);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Hospital)]
    public Task<BloodRequestResponse> Update(int id, UpdateBloodRequest request,
        [FromHeader(Name = ETags.IfMatchHeader)] string? ifMatch, CancellationToken ct) =>
        bloodRequests.UpdateAsync(id, request, ETags.ParseIfMatch(ifMatch), ct);

    [HttpPost("{id:int}/allocation")]
    [Authorize(Roles = Roles.LabTechnician)]
    public Task<BloodRequestResponse> Allocate(int id, CancellationToken ct) =>
        allocation.AllocateAsync(id, ct);

    [HttpPost("{id:int}/issue")]
    [Authorize(Roles = Roles.LabTechnician)]
    public Task<BloodRequestResponse> Issue(int id, CancellationToken ct) =>
        bloodRequests.IssueAsync(id, ct);

    [HttpPost("{id:int}/cancellation")]
    public Task<BloodRequestResponse> Cancel(int id, CancellationToken ct) =>
        bloodRequests.CancelAsync(id, ct);
}