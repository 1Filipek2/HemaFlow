using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class DonationService(IHemaFlowDbContext db, ICurrentUser currentUser, TimeProvider time,
    DonationSettings settings, ShelfLifeSettings shelfLife)
{
    public async Task<IReadOnlyList<DonationResponse>?> ListForDonorAsync(int donorId, CancellationToken ct)
    {
        if (!await db.Donors.AnyAsync(d => d.Id == donorId, ct)) return null;

        var donations = db.Donations.Where(d => d.DonorId == donorId)
            .OrderByDescending(d => d.Date).ThenByDescending(d => d.Id);
        return await ToResponses(donations).ToListAsync(ct);
    }

    public Task<DonationResponse?> GetAsync(int id, CancellationToken ct) =>
        ToResponses(db.Donations.Where(d => d.Id == id)).FirstOrDefaultAsync(ct);

    public async Task<DonationResponse?> RecordAsync(int donorId, RecordDonationRequest r, CancellationToken ct)
    {
        var bloodEstablishmentId = CurrentEstablishmentId();
        var donor = await db.Donors.Include(d => d.Donations).FirstOrDefaultAsync(d => d.Id == donorId, ct);
        if (donor is null) return null;

        var donation = donor.RecordDonation(bloodEstablishmentId, r.Date!.Value, r.VolumeMl, settings, shelfLife,
            time.Today());
        await db.SaveChangesAsync(ct);
        return await GetAsync(donation.Id, ct);
    }

    public async Task<DonationResponse?> UpdateAsync(int id, RecordDonationRequest r, CancellationToken ct)
    {
        var donation = await LoadOwnedAsync(id, ct);
        if (donation is null) return null;

        var otherDates = await db.Donations
            .Where(d => d.DonorId == donation.DonorId && d.Id != id)
            .Select(d => d.Date)
            .ToListAsync(ct);

        donation.Update(r.Date!.Value, r.VolumeMl, otherDates, settings, shelfLife, time.Today());
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<DonationResponse?> RecordTestResultAsync(int id, RecordTestResultRequest r,
        CancellationToken ct)
    {
        var donation = await LoadOwnedAsync(id, ct);
        if (donation is null) return null;

        donation.RecordTestResult(r.Passed!.Value, r.Note, time.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    private async Task<Donation?> LoadOwnedAsync(int id, CancellationToken ct)
    {
        var bloodEstablishmentId = CurrentEstablishmentId();
        return await db.Donations.Include(d => d.Donor).Include(d => d.Units)
            .FirstOrDefaultAsync(d => d.Id == id && d.BloodEstablishmentId == bloodEstablishmentId, ct);
    }

    private int CurrentEstablishmentId() => currentUser.BloodEstablishmentId
        ?? throw new InvalidInputException("The operation requires a lab technician with a blood establishment.");

    private IQueryable<DonationResponse> ToResponses(IQueryable<Donation> q)
    {
        var today = time.Today();
        return q.AsNoTracking().Select(d => new DonationResponse(
            d.Id, d.DonorId, d.BloodEstablishmentId, d.Date, d.VolumeMl, d.Status, d.TestedAt, d.TestNote,
            d.Units.OrderBy(u => u.Id).Select(u => new BloodUnitResponse(
                u.Id, u.DonationId, u.BloodEstablishmentId, u.ComponentType,
                BloodGroupNotation.Format(u.BloodGroup.Abo, u.BloodGroup.IsRhDPositive),
                u.VolumeMl, u.ExpiryDate, u.ExpiryDate < today, u.Status, u.BloodRequestId, u.DiscardReason))
                .ToList()));
    }
}