using HemaFlow.Api.Auth;
using HemaFlow.Api.Http;
using HemaFlow.Application;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HemaFlow.Api.Controllers;

[ApiController]
[Route("api/donors")]
[Produces("application/json")]
[Authorize(Roles = Roles.LabTechnician)]
public sealed class DonorsController(DonorService donors, DonationService donations, DonorImportService imports,
    ChangeHistoryService history) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<DonorResponse>> List([FromQuery] DonorFilter filter, CancellationToken ct) =>
        donors.ListAsync(filter, ct);

    [HttpGet("{id:int}")]
    public Task<DonorResponse> Get(int id, CancellationToken ct) =>
        donors.GetAsync(id, ct);

    [HttpGet("{id:int}/history")]
    public Task<PagedResult<ChangeEntryResponse>> History(int id, [FromQuery] Paging paging, CancellationToken ct) =>
        history.ForDonorAsync(id, paging, ct);

    [HttpPost]
    public async Task<ActionResult<DonorResponse>> Register(RegisterDonorRequest request, CancellationToken ct)
    {
        var donor = await donors.RegisterAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = donor.Id }, donor);
    }

    [HttpPost("import")]
    public async Task<ImportSummary> Import(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return await imports.ImportAsync(stream, ct);
    }

    [HttpPut("{id:int}")]
    public Task<DonorResponse> Update(int id, UpdateDonorRequest request,
        [FromHeader(Name = ETags.IfMatchHeader)] string? ifMatch, CancellationToken ct) =>
        donors.UpdateAsync(id, request, ETags.ParseIfMatch(ifMatch), ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await donors.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpGet("{id:int}/donations")]
    public Task<IReadOnlyList<DonationResponse>> ListDonations(int id, CancellationToken ct) =>
        donations.ListForDonorAsync(id, ct);

    [HttpPost("{id:int}/donations")]
    public async Task<ActionResult<DonationResponse>> RecordDonation(int id, RecordDonationRequest request,
        CancellationToken ct)
    {
        var donation = await donations.RecordAsync(id, request, ct);
        return CreatedAtAction(nameof(DonationsController.Get), "Donations", new { id = donation.Id }, donation);
    }
}