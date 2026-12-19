using HemaFlow.Application;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/donors")]
[Produces("application/json")]
public sealed class DonorsController(DonorService donors, DonationService donations) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<DonorResponse>> List([FromQuery] DonorFilter filter, CancellationToken ct) =>
        donors.ListAsync(filter, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DonorResponse>> Get(int id, CancellationToken ct) =>
        await donors.GetAsync(id, ct) is { } donor ? donor : NotFound();

    [HttpPost]
    public async Task<ActionResult<DonorResponse>> Register(RegisterDonorRequest request, CancellationToken ct)
    {
        var donor = await donors.RegisterAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = donor.Id }, donor);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<DonorResponse>> Update(int id, UpdateDonorRequest request, CancellationToken ct) =>
        await donors.UpdateAsync(id, request, ct) is { } donor ? donor : NotFound();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await donors.DeleteAsync(id, ct) ? NoContent() : NotFound();

    [HttpGet("{id:int}/donations")]
    public async Task<ActionResult<IReadOnlyList<DonationResponse>>> ListDonations(int id, CancellationToken ct) =>
        await donations.ListForDonorAsync(id, ct) is { } list ? Ok(list) : NotFound();

    [HttpPost("{id:int}/donations")]
    public async Task<ActionResult<DonationResponse>> RecordDonation(int id, RecordDonationRequest request,
        CancellationToken ct)
    {
        var donation = await donations.RecordAsync(id, request, ct);
        if (donation is null) return NotFound();
        return CreatedAtAction(nameof(DonationsController.Get), "Donations", new { id = donation.Id }, donation);
    }
}