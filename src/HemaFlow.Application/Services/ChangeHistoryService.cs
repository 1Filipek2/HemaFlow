using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class ChangeHistoryService(IHemaFlowDbContext db, ICurrentUser currentUser, DonorService donors,
    DonationService donations, BloodUnitService bloodUnits, BloodRequestService bloodRequests)
{
    public async Task<PagedResult<ChangeEntryResponse>> ForDonorAsync(int id, Paging paging, CancellationToken ct)
    {
        currentUser.RequireBloodEstablishmentId();
        var history = await ListAsync(nameof(Donor), id, paging, ct);
        if (history.TotalCount == 0) await donors.GetAsync(id, ct);
        return history;
    }

    public async Task<PagedResult<ChangeEntryResponse>> ForDonationAsync(int id, Paging paging, CancellationToken ct)
    {
        await donations.GetAsync(id, ct);
        return await ListAsync(nameof(Donation), id, paging, ct);
    }

    public async Task<PagedResult<ChangeEntryResponse>> ForBloodUnitAsync(int id, Paging paging, CancellationToken ct)
    {
        await bloodUnits.GetAsync(id, ct);
        return await ListAsync(nameof(BloodUnit), id, paging, ct);
    }

    public async Task<PagedResult<ChangeEntryResponse>> ForBloodRequestAsync(int id, Paging paging,
        CancellationToken ct)
    {
        await bloodRequests.GetAsync(id, ct);
        return await ListAsync(nameof(BloodRequest), id, paging, ct);
    }

    private Task<PagedResult<ChangeEntryResponse>> ListAsync(string entityName, int entityId, Paging paging,
        CancellationToken ct) =>
        db.ChangeEntries.AsNoTracking()
            .Where(c => c.EntityName == entityName && c.EntityId == entityId)
            .OrderByDescending(c => c.Id)
            .Select(ChangeEntryResponse.Projection)
            .ToPagedResultAsync(paging, ct);
}