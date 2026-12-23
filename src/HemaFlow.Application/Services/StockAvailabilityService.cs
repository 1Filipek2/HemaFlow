using HemaFlow.Application.Dto;
using HemaFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed class StockAvailabilityService(IHemaFlowDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    public async Task<IReadOnlyList<StockAvailability>> ListAsync(CancellationToken ct)
    {
        var hospitalId = currentUser.RequireHospitalId();
        var today = time.Today();
        var bloodEstablishmentId = await db.Hospitals
            .Where(h => h.Id == hospitalId)
            .Select(h => h.BloodEstablishmentId)
            .SingleAsync(ct);

        var counts = await db.BloodUnits.AsNoTracking()
            .Where(u => u.Status == BloodUnitStatus.Available
                        && u.BloodEstablishmentId == bloodEstablishmentId
                        && u.ExpiryDate >= today)
            .GroupBy(u => new { u.ComponentType, u.BloodGroup.Abo, u.BloodGroup.IsRhDPositive })
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => (x.Key.ComponentType, new BloodGroup(x.Key.Abo, x.Key.IsRhDPositive)),
                x => x.Count, ct);

        return (from componentType in Enum.GetValues<ComponentType>()
                from abo in Enum.GetValues<AboGroup>()
                from isRhDPositive in new[] { false, true }
                let bloodGroup = new BloodGroup(abo, isRhDPositive)
                let count = counts.GetValueOrDefault((componentType, bloodGroup))
                select new StockAvailability(componentType, bloodGroup.ToString(), StockLevelRule.Of(count)))
            .ToList();
    }
}