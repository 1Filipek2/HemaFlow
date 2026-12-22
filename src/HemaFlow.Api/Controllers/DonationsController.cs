using HemaFlow.Api.Auth;
using HemaFlow.Api.Http;
using HemaFlow.Application;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/donations")]
[Produces("application/json")]
[Authorize(Roles = Roles.LabTechnician)]
public sealed class DonationsController(DonationService donations, ChangeHistoryService history) : ControllerBase
{
    [HttpGet("{id:int}")]
    public Task<DonationResponse> Get(int id, CancellationToken ct) =>
        donations.GetAsync(id, ct);

    [HttpGet("{id:int}/history")]
    public Task<PagedResult<ChangeEntryResponse>> History(int id, [FromQuery] Paging paging, CancellationToken ct) =>
        history.ForDonationAsync(id, paging, ct);

    [HttpPut("{id:int}")]
    public Task<DonationResponse> Update(int id, RecordDonationRequest request,
        [FromHeader(Name = ETags.IfMatchHeader)] string? ifMatch, CancellationToken ct) =>
        donations.UpdateAsync(id, request, ETags.ParseIfMatch(ifMatch), ct);

    [HttpPost("{id:int}/test-result")]
    public Task<DonationResponse> RecordTestResult(int id, RecordTestResultRequest request, CancellationToken ct) =>
        donations.RecordTestResultAsync(id, request, ct);
}