using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class AllocationService(IHemaFlowDbContext db, ICurrentUser currentUser,
    BloodRequestService bloodRequests, IEnumerable<IComponentCompatibility> compatibilities, TimeProvider time)
{
    public async Task<BloodRequestResponse> AllocateAsync(int bloodRequestId, CancellationToken ct)
    {
        currentUser.RequireBloodEstablishmentId();
        var request = await bloodRequests.LoadForChangeAsync(bloodRequestId, ct);
        if (request.Status is not (BloodRequestStatus.New or BloodRequestStatus.OnHold))
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition, "Blood request cannot be allocated",
                $"The blood request is {request.Status}.");

        var now = time.GetUtcNow();
        var compatibility = compatibilities.Single(c => c.ComponentType == request.ComponentType);
        var candidates = await LoadCandidatesAsync(request, SlovakTime.DateOf(now), ct);
        var selected = FefoSelection.Select(candidates, request, compatibility, now);

        if (selected.Count < request.Quantity)
        {
            request.PutOnHold(HoldReason.Shortage);
        }
        else
        {
            foreach (var unit in selected) unit.AllocateTo(request, compatibility, now);
            request.CompleteAllocation();
        }

        await SaveAllocationAsync(bloodRequestId, ct);
        return await bloodRequests.GetAsync(bloodRequestId, ct);
    }

    private async Task SaveAllocationAsync(int bloodRequestId, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(e => e.Entity is BloodUnit))
        {
            throw new BloodUnitTakenException(bloodRequestId, ex);
        }
    }

    private Task<List<BloodUnit>> LoadCandidatesAsync(BloodRequest request, DateOnly today, CancellationToken ct) =>
        db.BloodUnits
            .Where(u => u.Status == BloodUnitStatus.Available
                        && u.BloodEstablishmentId == request.BloodEstablishmentId
                        && u.ComponentType == request.ComponentType
                        && u.ExpiryDate >= today)
            .ToListAsync(ct);
}