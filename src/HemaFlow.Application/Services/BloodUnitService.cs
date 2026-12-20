using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class BloodUnitService(IHemaFlowDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    public Task<PagedResult<BloodUnitResponse>> ListAsync(BloodUnitFilter filter, CancellationToken ct)
    {
        var q = VisibleToCurrentUser();

        if (BloodGroup.TryParse(filter.BloodGroup, out var bloodGroup))
            q = q.Where(u => u.BloodGroup.Abo == bloodGroup.Abo
                             && u.BloodGroup.IsRhDPositive == bloodGroup.IsRhDPositive);

        if (filter.ComponentType is { } componentType)
            q = q.Where(u => u.ComponentType == componentType);

        if (filter.Status is { } status)
            q = q.Where(u => u.Status == status);

        if (filter.ExpiresBy is { } expiresBy)
            q = q.Where(u => u.ExpiryDate <= expiresBy);

        var sort = SortOrder.ParseOrDefault(filter.Sort, SortFields.BloodUnits, new SortOrder("expiryDate", false));
        var desc = sort.Descending;
        var sorted = sort.Field switch
        {
            "bloodGroup" => q.SortBy(u => u.BloodGroup.Abo == AboGroup.O ? 0
                    : u.BloodGroup.Abo == AboGroup.A ? 1
                    : u.BloodGroup.Abo == AboGroup.B ? 2 : 3, desc)
                .ThenSortBy(u => u.BloodGroup.IsRhDPositive, desc),
            "componentType" => q.SortBy(u => u.ComponentType == ComponentType.RedCells ? 0 : 1, desc),
            "status" => q.SortBy(u => u.Status == BloodUnitStatus.Quarantined ? 0
                : u.Status == BloodUnitStatus.Available ? 1
                : u.Status == BloodUnitStatus.Allocated ? 2
                : u.Status == BloodUnitStatus.Issued ? 3 : 4, desc),
            _ => q.SortBy(u => u.ExpiryDate, desc),
        };

        return sorted.ThenBy(u => u.ExpiryDate).ThenBy(u => u.Id)
            .Select(BloodUnitResponse.Projection(time.Today()))
            .ToPagedResultAsync(filter, ct);
    }

    public async Task<BloodUnitResponse> GetAsync(int id, CancellationToken ct) =>
        await VisibleToCurrentUser().Where(u => u.Id == id)
            .Select(BloodUnitResponse.Projection(time.Today()))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException(nameof(BloodUnit), id);

    public async Task<BloodUnitResponse> DiscardAsync(int id, DiscardBloodUnitRequest r, CancellationToken ct)
    {
        var unit = await VisibleToCurrentUser().AsTracking().FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException(nameof(BloodUnit), id);
        unit.Discard(r.Reason);
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    private IQueryable<BloodUnit> VisibleToCurrentUser()
    {
        var q = db.BloodUnits.AsNoTracking();
        return currentUser.BloodEstablishmentId is { } establishmentId
            ? q.Where(u => u.BloodEstablishmentId == establishmentId)
            : q;
    }
}