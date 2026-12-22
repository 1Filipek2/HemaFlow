using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class DonorService(IHemaFlowDbContext db, ICurrentUser currentUser, TimeProvider time,
    DonationSettings settings)
{
    public const string DuplicateDonor = "DUPLICATE_DONOR";
    public const string DonorHasDonations = "DONOR_HAS_DONATIONS";

    public Task<PagedResult<DonorResponse>> ListAsync(DonorFilter filter, CancellationToken ct)
    {
        currentUser.RequireBloodEstablishmentId();
        IQueryable<Donor> q = db.Donors.AsNoTracking();

        if (filter.BloodEstablishmentId is { } establishmentId)
            q = q.Where(d => d.BloodEstablishmentId == establishmentId);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = filter.Search.Trim().ToLower();
            q = q.Where(d => d.FirstName.ToLower().Contains(pattern) || d.LastName.ToLower().Contains(pattern));
        }

        if (BloodGroup.TryParse(filter.BloodGroup, out var bloodGroup))
            q = q.Where(d => d.BloodGroup.Abo == bloodGroup.Abo
                             && d.BloodGroup.IsRhDPositive == bloodGroup.IsRhDPositive);

        if (filter.Eligible is { } eligible)
            q = q.Where(EligibilityRule.Filter(eligible, time.Today(), settings));

        var sort = SortOrder.ParseOrDefault(filter.Sort, SortFields.Donors, new SortOrder("lastName", false));
        var desc = sort.Descending;
        var sorted = sort.Field switch
        {
            "dateOfBirth" => q.SortBy(d => d.DateOfBirth, desc),
            "bloodGroup" => q.SortBy(d => d.BloodGroup.Abo == AboGroup.O ? 0
                    : d.BloodGroup.Abo == AboGroup.A ? 1
                    : d.BloodGroup.Abo == AboGroup.B ? 2 : 3, desc)
                .ThenSortBy(d => d.BloodGroup.IsRhDPositive, desc),
            "lastDonationDate" => q.OrderBy(d => d.Donations.Count == 0)
                .ThenSortBy(d => d.Donations.Max(o => (DateOnly?)o.Date), desc),
            _ => q.SortBy(d => d.LastName, desc),
        };

        return sorted.ThenBy(d => d.LastName).ThenBy(d => d.FirstName).ThenBy(d => d.Id)
            .Select(DonorResponse.Projection(time.Today(), settings))
            .ToPagedResultAsync(filter, ct);
    }

    public async Task<DonorResponse> GetAsync(int id, CancellationToken ct)
    {
        currentUser.RequireBloodEstablishmentId();
        return await db.Donors.AsNoTracking().Where(d => d.Id == id)
            .Select(DonorResponse.Projection(time.Today(), settings))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(Donor), id);
    }

    public async Task<DonorResponse> RegisterAsync(RegisterDonorRequest r, CancellationToken ct)
    {
        var bloodEstablishmentId = currentUser.RequireBloodEstablishmentId();
        await EnsureNotDuplicateAsync(r.FirstName, r.LastName, r.DateOfBirth!.Value, ct);
        var donor = Donor.Register(r.FirstName, r.LastName, r.DateOfBirth.Value, BloodGroup.Parse(r.BloodGroup),
            bloodEstablishmentId, r.Email, time.Today(), settings);
        db.Donors.Add(donor);
        await db.SaveChangesAsync(ct);
        return await GetAsync(donor.Id, ct);
    }

    public async Task<DonorResponse> UpdateAsync(int id, UpdateDonorRequest r, uint expectedVersion,
        CancellationToken ct)
    {
        var donor = await LoadOwnedAsync(id, ct, includeDonations: true);
        donor.EnsureVersion(expectedVersion);
        await EnsureNotDuplicateAsync(r.FirstName, r.LastName, r.DateOfBirth!.Value, ct, id);
        donor.Update(r.FirstName, r.LastName, r.Email, r.DateOfBirth.Value, BloodGroup.Parse(r.BloodGroup),
            time.Today(), settings);
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var donor = await LoadOwnedAsync(id, ct);
        var donationCount = await db.Donations.CountAsync(d => d.DonorId == id, ct);
        if (donationCount > 0)
            throw new RuleViolationException(DonorHasDonations, "Donor cannot be deleted",
                $"The donor has {donationCount} donation(s). Deleting would break the links to blood units.");

        db.Donors.Remove(donor);
        await db.SaveChangesAsync(ct);
    }

    private async Task<Donor> LoadOwnedAsync(int id, CancellationToken ct, bool includeDonations = false)
    {
        var bloodEstablishmentId = currentUser.RequireBloodEstablishmentId();
        IQueryable<Donor> q = includeDonations ? db.Donors.Include(d => d.Donations) : db.Donors;
        return await q.FirstOrDefaultAsync(d => d.Id == id && d.BloodEstablishmentId == bloodEstablishmentId, ct)
            ?? throw new NotFoundException(nameof(Donor), id);
    }

    private async Task EnsureNotDuplicateAsync(string firstName, string lastName, DateOnly dateOfBirth,
        CancellationToken ct, int? exceptId = null)
    {
        var first = firstName.Trim().ToLower();
        var last = lastName.Trim().ToLower();
        var exists = await db.Donors.AsNoTracking()
            .AnyAsync(d => d.Id != exceptId && d.FirstName.ToLower() == first && d.LastName.ToLower() == last
                           && d.DateOfBirth == dateOfBirth, ct);
        if (exists)
            throw new RuleViolationException(DuplicateDonor, "Donor already exists",
                $"Donor {firstName} {lastName} born {dateOfBirth:yyyy-MM-dd} already exists.");
    }
}