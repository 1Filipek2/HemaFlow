using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class DonationService(IHemaFlowDbContext db, ICurrentUser currentUser, TimeProvider time,
    DonationSettings settings, ShelfLifeSettings shelfLife)
{
    public async Task<IReadOnlyList<DonationResponse>> ListForDonorAsync(int donorId, CancellationToken ct)
    {
        currentUser.RequireBloodEstablishmentId();
        if (!await db.Donors.AnyAsync(d => d.Id == donorId, ct))
            throw new NotFoundException(nameof(Donor), donorId);

        var donations = db.Donations.Where(d => d.DonorId == donorId)
            .OrderByDescending(d => d.Date).ThenByDescending(d => d.Id);
        return await ToResponses(donations).ToListAsync(ct);
    }

    public async Task<DonationResponse> GetAsync(int id, CancellationToken ct)
    {
        currentUser.RequireBloodEstablishmentId();
        return await ToResponses(db.Donations.Where(d => d.Id == id)).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(Donation), id);
    }

    public async Task<DonationResponse> RecordAsync(int donorId, RecordDonationRequest r, CancellationToken ct)
    {
        var bloodEstablishmentId = currentUser.RequireBloodEstablishmentId();
        var donor = await db.Donors.Include(d => d.Donations).FirstOrDefaultAsync(d => d.Id == donorId, ct)
            ?? throw new NotFoundException(nameof(Donor), donorId);

        var donation = donor.RecordDonation(bloodEstablishmentId, r.Date!.Value, r.VolumeMl, settings, shelfLife,
            time.Today());
        RequireUnchangedDonor(donor);
        await db.SaveChangesAsync(ct);
        return await GetAsync(donation.Id, ct);
    }

    public async Task<DonationResponse> UpdateAsync(int id, RecordDonationRequest r, uint expectedVersion,
        CancellationToken ct)
    {
        var donation = await LoadOwnedAsync(id, ct);
        donation.EnsureVersion(expectedVersion);
        var otherDates = await db.Donations
            .Where(d => d.DonorId == donation.DonorId && d.Id != id)
            .Select(d => d.Date)
            .ToListAsync(ct);

        donation.Update(r.Date!.Value, r.VolumeMl, otherDates, settings, shelfLife, time.Today());
        RequireUnchangedDonor(donation.Donor);
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<DonationResponse> RecordTestResultAsync(int id, RecordTestResultRequest r, CancellationToken ct)
    {
        var donation = await LoadOwnedAsync(id, ct);
        donation.RecordTestResult(r.Passed!.Value, r.Note, time.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    private void RequireUnchangedDonor(Donor donor) =>
        db.Entry(donor).Property(d => d.LastName).IsModified = true;

    private async Task<Donation> LoadOwnedAsync(int id, CancellationToken ct)
    {
        var bloodEstablishmentId = currentUser.RequireBloodEstablishmentId();
        return await db.Donations.Include(d => d.Donor).Include(d => d.Units)
            .FirstOrDefaultAsync(d => d.Id == id && d.BloodEstablishmentId == bloodEstablishmentId, ct)
            ?? throw new NotFoundException(nameof(Donation), id);
    }

    private IQueryable<DonationResponse> ToResponses(IQueryable<Donation> q)
    {
        var today = time.Today();
        return q.AsNoTracking().Select(d => new DonationResponse(
            d.Id, d.DonorId, d.BloodEstablishmentId, d.Date, d.VolumeMl, d.Status, d.TestedAt, d.TestNote,
            d.Units.AsQueryable().OrderBy(u => u.Id).Select(BloodUnitResponse.Projection(today)).ToList(),
            d.Version));
    }
}