namespace HemaFlow.Domain;

public class Donation : IVersioned
{
    private readonly List<BloodUnit> _units = [];

    private Donation() { }

    internal Donation(Donor donor, int bloodEstablishmentId, DateOnly date, int volumeMl, DonationSettings settings,
        ShelfLifeSettings shelfLife)
    {
        EnsureValidVolume(volumeMl);
        if (bloodEstablishmentId <= 0) throw new InvalidInputException("A donation must have a blood establishment.");
        Donor = donor;
        BloodEstablishmentId = bloodEstablishmentId;
        Date = date;
        VolumeMl = volumeMl;
        Status = DonationStatus.Collected;
        SplitIntoUnits(settings, shelfLife);
    }

    public int Id { get; private set; }
    public int DonorId { get; private set; }
    public Donor Donor { get; private set; } = null!;
    public int BloodEstablishmentId { get; private set; }
    public BloodEstablishment BloodEstablishment { get; private set; } = null!;
    public DateOnly Date { get; private set; }
    public int VolumeMl { get; private set; }
    public DonationStatus Status { get; private set; }
    public DateTimeOffset? TestedAt { get; private set; }
    public string? TestNote { get; private set; }
    public IReadOnlyCollection<BloodUnit> Units => _units;
    public uint Version { get; private set; }

    public void Update(DateOnly date, int volumeMl, IEnumerable<DateOnly> otherDonationDates, DonationSettings settings,
        ShelfLifeSettings shelfLife, DateOnly today)
    {
        EnsureValidVolume(volumeMl);
        if (Status != DonationStatus.Collected)
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition, "Donation can no longer be changed",
                $"The donation is {Status}; it can be changed only while Collected.");
        Donor.EnsureCanDonate(date, otherDonationDates, settings, today);

        if (date == Date && volumeMl == VolumeMl) return;

        Date = date;
        VolumeMl = volumeMl;
        var redCellsMl = RedCellVolume(VolumeMl, settings);
        foreach (var unit in _units)
            unit.RecalculateFromDonation(
                unit.ComponentType == ComponentType.RedCells ? redCellsMl : VolumeMl - redCellsMl, shelfLife);
    }

    public void RecordTestResult(bool passed, string? note, DateTimeOffset now)
    {
        if (Status != DonationStatus.Collected)
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition,
                "Donation test result already recorded",
                $"The donation is {Status}.");

        foreach (var unit in _units)
        {
            if (passed)
                unit.ReleaseFromQuarantine();
            else
                unit.DiscardAfterFailedTest();
        }

        Status = passed ? DonationStatus.Released : DonationStatus.Discarded;
        TestedAt = now;
        TestNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    private void SplitIntoUnits(DonationSettings settings, ShelfLifeSettings shelfLife)
    {
        var redCellsMl = RedCellVolume(VolumeMl, settings);
        _units.Add(new BloodUnit(this, ComponentType.RedCells, redCellsMl, shelfLife));
        _units.Add(new BloodUnit(this, ComponentType.Plasma, VolumeMl - redCellsMl, shelfLife));
    }

    private static int RedCellVolume(int volumeMl, DonationSettings settings) =>
        (int)Math.Round(volumeMl * settings.RedCellShare);

    private static void EnsureValidVolume(int volumeMl)
    {
        if (volumeMl <= 0) throw new InvalidInputException("Donation volume must be positive.");
    }
}