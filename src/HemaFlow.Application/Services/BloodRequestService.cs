using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class BloodRequestService(IHemaFlowDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    public Task<PagedResult<BloodRequestResponse>> ListAsync(BloodRequestFilter filter, CancellationToken ct)
    {
        var q = VisibleToCurrentUser();

        if (filter.Status is { } status)
            q = q.Where(r => r.Status == status);

        if (filter.Priority is { } priority)
            q = q.Where(r => r.Priority == priority);

        if (filter.ComponentType is { } componentType)
            q = q.Where(r => r.ComponentType == componentType);

        if (filter.HospitalId is { } hospitalId)
            q = q.Where(r => r.HospitalId == hospitalId);

        var sort = SortOrder.ParseOrDefault(filter.Sort, SortFields.BloodRequests, new SortOrder("createdAt", true));
        var desc = sort.Descending;
        var sorted = sort.Field switch
        {
            "priority" => q.SortBy(r => r.Priority == Priority.Emergency ? 2
                : r.Priority == Priority.Urgent ? 1 : 0, desc),
            "status" => q.SortBy(r => r.Status == BloodRequestStatus.New ? 0
                : r.Status == BloodRequestStatus.OnHold ? 1
                : r.Status == BloodRequestStatus.Allocated ? 2
                : r.Status == BloodRequestStatus.Issued ? 3 : 4, desc),
            _ => q.SortBy(r => r.CreatedAt, desc),
        };

        return sorted.ThenByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Select(BloodRequestResponse.Projection)
            .ToPagedResultAsync(filter, ct);
    }

    public async Task<BloodRequestResponse> GetAsync(int id, CancellationToken ct) =>
        await VisibleToCurrentUser().Where(r => r.Id == id)
            .Select(BloodRequestResponse.Projection)
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException(nameof(BloodRequest), id);

    public async Task<BloodRequestResponse> CreateAsync(CreateBloodRequest r, CancellationToken ct)
    {
        var hospitalId = currentUser.RequireHospitalId();
        var bloodEstablishmentId = await db.Hospitals
            .Where(h => h.Id == hospitalId)
            .Select(h => h.BloodEstablishmentId)
            .SingleAsync(ct);

        var request = BloodRequest.Create(hospitalId, bloodEstablishmentId, r.ComponentType!.Value,
            ParsePatientGroup(r.PatientBloodGroup), r.Quantity, r.Priority!.Value, r.Note, time.GetUtcNow());
        db.BloodRequests.Add(request);
        await db.SaveChangesAsync(ct);
        return await GetAsync(request.Id, ct);
    }

    public async Task<BloodRequestResponse> UpdateAsync(int id, UpdateBloodRequest r, uint expectedVersion,
        CancellationToken ct)
    {
        var hospitalId = currentUser.RequireHospitalId();
        var request = await db.BloodRequests.Include(x => x.Units)
            .FirstOrDefaultAsync(x => x.Id == id && x.HospitalId == hospitalId, ct)
            ?? throw new NotFoundException(nameof(BloodRequest), id);
        request.EnsureVersion(expectedVersion);

        request.Update(r.ComponentType!.Value, ParsePatientGroup(r.PatientBloodGroup), r.Quantity, r.Priority!.Value,
            r.Note);
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<BloodRequestResponse> IssueAsync(int id, CancellationToken ct)
    {
        currentUser.RequireBloodEstablishmentId();
        var request = await LoadForChangeAsync(id, ct);
        request.Issue(time.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<BloodRequestResponse> CancelAsync(int id, CancellationToken ct)
    {
        var request = await LoadForChangeAsync(id, ct);
        request.Cancel(time.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    internal async Task<BloodRequest> LoadForChangeAsync(int id, CancellationToken ct) =>
        await VisibleToCurrentUser().AsTracking().Include(r => r.Units).FirstOrDefaultAsync(r => r.Id == id, ct)
        ?? throw new NotFoundException(nameof(BloodRequest), id);

    private IQueryable<BloodRequest> VisibleToCurrentUser()
    {
        if (currentUser.BloodEstablishmentId is { } establishmentId)
            return db.BloodRequests.AsNoTracking().Where(r => r.BloodEstablishmentId == establishmentId);
        if (currentUser.HospitalId is { } hospitalId)
            return db.BloodRequests.AsNoTracking().Where(r => r.HospitalId == hospitalId);
        throw new ForbiddenException("The user has no blood establishment or hospital.");
    }

    private static BloodGroup? ParsePatientGroup(string? text) =>
        BloodGroup.TryParse(text, out var bloodGroup) ? bloodGroup : null;
}