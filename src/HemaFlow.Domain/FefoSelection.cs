namespace HemaFlow.Domain;

public static class FefoSelection
{
    public static IReadOnlyList<BloodUnit> Select(
        IEnumerable<BloodUnit> candidates,
        BloodRequest request,
        IComponentCompatibility compatibility,
        DateTimeOffset now) =>
        candidates
            .Where(u => u.Status == BloodUnitStatus.Available
                        && u.BloodEstablishmentId == request.BloodEstablishmentId
                        && u.ComponentType == request.ComponentType
                        && !u.IsExpired(now)
                        && compatibility.IsCompatible(request.PatientBloodGroup, u.BloodGroup))
            .OrderBy(u => u.ExpiryDate)
            .ThenBy(u => request.PatientBloodGroup.HasValue && u.BloodGroup == request.PatientBloodGroup.Value ? 0 : 1)
            .ThenBy(u => u.Id)
            .Take(request.Quantity)
            .ToList();
}