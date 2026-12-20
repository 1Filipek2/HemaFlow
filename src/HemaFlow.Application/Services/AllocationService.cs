using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class AllocationService(IHemaFlowDbContext db, ICurrentUser currentUser,
    BloodRequestService bloodRequests, IEnumerable<IComponentCompatibility> compatibilities, TimeProvider time)
{
    public async Task<BloodRequestResponse> AllocateAsync(int bloodRequestId, CancellationToken ct)
    {
        var request = await LoadOwnedAsync(bloodRequestId, ct);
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

        await db.SaveChangesAsync(ct);
        return await bloodRequests.GetAsync(bloodRequestId, ct);
    }

    private async Task<BloodRequest> LoadOwnedAsync(int id, CancellationToken ct)
    {
        var bloodEstablishmentId = currentUser.BloodEstablishmentId
            ?? throw new InvalidInputException("The operation requires a lab technician with a blood establishment.");
        return await db.BloodRequests.Include(r => r.Units)
            .FirstOrDefaultAsync(r => r.Id == id && r.BloodEstablishmentId == bloodEstablishmentId, ct)
            ?? throw new NotFoundException(nameof(BloodRequest), id);
    }

    private Task<List<BloodUnit>> LoadCandidatesAsync(BloodRequest request, DateOnly today, CancellationToken ct) =>
        db.BloodUnits
            .Where(u => u.Status == BloodUnitStatus.Available
                        && u.BloodEstablishmentId == request.BloodEstablishmentId
                        && u.ComponentType == request.ComponentType
                        && u.ExpiryDate >= today)
            .ToListAsync(ct);
}