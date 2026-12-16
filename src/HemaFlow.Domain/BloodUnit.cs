namespace HemaFlow.Domain;

public class BloodUnit
{
    private BloodUnit() { }

    internal BloodUnit(Donation donation, ComponentType componentType, int volumeMl, ShelfLifeSettings shelfLife)
    {
        Donation = donation;
        BloodEstablishmentId = donation.BloodEstablishmentId;
        ComponentType = componentType;
        BloodGroup = donation.Donor.BloodGroup;
        VolumeMl = volumeMl;
        ExpiryDate = donation.Date.AddDays(shelfLife.DaysFor(componentType));
        Status = BloodUnitStatus.Quarantined;
    }

    public int Id { get; private set; }
    public int DonationId { get; private set; }
    public Donation Donation { get; private set; } = null!;
    public int BloodEstablishmentId { get; private set; }
    public BloodEstablishment BloodEstablishment { get; private set; } = null!;
    public ComponentType ComponentType { get; private set; }
    public BloodGroup BloodGroup { get; private set; }
    public int VolumeMl { get; private set; }
    public DateOnly ExpiryDate { get; private set; }
    public BloodUnitStatus Status { get; private set; }
    public string? DiscardReason { get; private set; }
    public int? BloodRequestId { get; private set; }
    public BloodRequest? BloodRequest { get; private set; }
    public uint Version { get; private set; }

    public bool IsExpired(DateTimeOffset now) => ExpiryDate < SlovakTime.DateOf(now);

    public void EnsureCanAllocateTo(BloodRequest request, IComponentCompatibility compatibility, DateTimeOffset now)
    {
        if (Status != BloodUnitStatus.Available)
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition, "Blood unit is not available",
                $"Blood unit {Id} is {Status}.");
        if (BloodEstablishmentId != request.BloodEstablishmentId)
            throw new RuleViolationException(RuleCodes.P1UnitAtOtherEstablishment,
                "Blood unit belongs to another blood establishment",
                $"Blood unit {Id} is at blood establishment {BloodEstablishmentId}, the request belongs to blood establishment {request.BloodEstablishmentId}.");
        if (IsExpired(now))
            throw new RuleViolationException(RuleCodes.P1UnitExpired, "Blood unit is expired",
                $"Blood unit {Id} expired on {ExpiryDate:yyyy-MM-dd}.");
        if (ComponentType != request.ComponentType || compatibility.ComponentType != ComponentType)
            throw new RuleViolationException(RuleCodes.P1WrongComponentType, "Wrong component type",
                $"The request asks for {request.ComponentType}, the blood unit is {ComponentType}.");
        if (!compatibility.IsCompatible(request.PatientBloodGroup, BloodGroup))
            throw new RuleViolationException(RuleCodes.P1IncompatibleBloodGroup, "Incompatible blood group",
                $"{ComponentType} {BloodGroup} cannot be given to a patient with {RecipientText(request)}.");
        request.EnsureAcceptsUnits();
    }

    public void AllocateTo(BloodRequest request, IComponentCompatibility compatibility, DateTimeOffset now)
    {
        EnsureCanAllocateTo(request, compatibility, now);
        Status = BloodUnitStatus.Allocated;
        BloodRequest = request;
        request.AttachUnit(this);
    }

    internal void EnsureCanIssue(DateTimeOffset now)
    {
        if (Status != BloodUnitStatus.Allocated)
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition, "Blood unit cannot be issued",
                $"Blood unit {Id} is {Status}.");
        if (IsExpired(now))
            throw new RuleViolationException(RuleCodes.P1UnitExpired, "Blood unit expired in the meantime",
                $"Blood unit {Id} expired on {ExpiryDate:yyyy-MM-dd}; cancel the request and allocate again.");
    }

    internal void Issue() => Status = BloodUnitStatus.Issued;

    internal void EnsureCanDeallocate()
    {
        if (Status != BloodUnitStatus.Allocated)
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition, "Blood unit cannot be deallocated",
                $"Blood unit {Id} is {Status}.");
    }

    internal void Deallocate(DateTimeOffset now)
    {
        BloodRequest = null;
        BloodRequestId = null;
        if (IsExpired(now))
        {
            Status = BloodUnitStatus.Discarded;
            DiscardReason = "expired while allocated";
        }
        else
        {
            Status = BloodUnitStatus.Available;
        }
    }

    internal void ReleaseFromQuarantine()
    {
        if (Status != BloodUnitStatus.Quarantined)
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition,
                "Blood unit cannot be released from quarantine", $"Blood unit {Id} is {Status}.");
        Status = BloodUnitStatus.Available;
    }

    internal void DiscardAfterFailedTest()
    {
        if (Status != BloodUnitStatus.Quarantined)
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition,
                "Blood unit cannot be discarded after testing", $"Blood unit {Id} is {Status}.");
        Status = BloodUnitStatus.Discarded;
        DiscardReason = "failed donation testing";
    }

    internal void RecalculateFromDonation(int volumeMl, ShelfLifeSettings shelfLife)
    {
        VolumeMl = volumeMl;
        ExpiryDate = Donation.Date.AddDays(shelfLife.DaysFor(ComponentType));
    }

    public void Discard(string reason)
    {
        if (Status != BloodUnitStatus.Available)
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition, "Blood unit cannot be discarded",
                $"Only an available blood unit can be discarded, this one is {Status}.");
        Status = BloodUnitStatus.Discarded;
        DiscardReason = string.IsNullOrWhiteSpace(reason) ? "not specified" : reason.Trim();
    }

    private static string RecipientText(BloodRequest request) =>
        request.PatientBloodGroup.HasValue ? $"group {request.PatientBloodGroup.Value}" : "unknown group";
}