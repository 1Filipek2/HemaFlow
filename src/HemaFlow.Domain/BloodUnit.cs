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
}