using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/donations")]
[Produces("application/json")]
public sealed class DonationsController(DonationService donations) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DonationResponse>> Get(int id, CancellationToken ct) =>
        await donations.GetAsync(id, ct) is { } donation ? donation : NotFound();

    [HttpPut("{id:int}")]
    public async Task<ActionResult<DonationResponse>> Update(int id, RecordDonationRequest request,
        CancellationToken ct) =>
        await donations.UpdateAsync(id, request, ct) is { } donation ? donation : NotFound();

    [HttpPost("{id:int}/test-result")]
    public async Task<ActionResult<DonationResponse>> RecordTestResult(int id, RecordTestResultRequest request,
        CancellationToken ct) =>
        await donations.RecordTestResultAsync(id, request, ct) is { } donation ? donation : NotFound();
}