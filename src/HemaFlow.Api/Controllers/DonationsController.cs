using HemaFlow.Api.Auth;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/donations")]
[Produces("application/json")]
[Authorize(Roles = Roles.LabTechnician)]
public sealed class DonationsController(DonationService donations) : ControllerBase
{
    [HttpGet("{id:int}")]
    public Task<DonationResponse> Get(int id, CancellationToken ct) =>
        donations.GetAsync(id, ct);

    [HttpPut("{id:int}")]
    public Task<DonationResponse> Update(int id, RecordDonationRequest request, CancellationToken ct) =>
        donations.UpdateAsync(id, request, ct);

    [HttpPost("{id:int}/test-result")]
    public Task<DonationResponse> RecordTestResult(int id, RecordTestResultRequest request, CancellationToken ct) =>
        donations.RecordTestResultAsync(id, request, ct);
}