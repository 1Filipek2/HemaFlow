namespace HemaFlow.Domain;

public class Donor : IVersioned
{
    private readonly List<Donation> _donations = [];

    private Donor() { }

    public int Id { get; private set; }
    public string FirstName { get; private set; } = "";
    public string LastName { get; private set; } = "";
    public DateOnly DateOfBirth { get; private set; }
    public BloodGroup BloodGroup { get; private set; }
    public string? Email { get; private set; }
    public int BloodEstablishmentId { get; private set; }
    public BloodEstablishment BloodEstablishment { get; private set; } = null!;
    public IReadOnlyCollection<Donation> Donations => _donations;
    public uint Version { get; private set; }

    public static Donor Register(string firstName, string lastName, DateOnly dateOfBirth, BloodGroup bloodGroup,
        int bloodEstablishmentId, string? email, DateOnly today, DonationSettings settings)
    {
        EnsureNameGiven(firstName, lastName);
        if (bloodEstablishmentId <= 0) throw new InvalidInputException("A donor must have a home blood establishment.");
        var donor = new Donor
        {
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            DateOfBirth = dateOfBirth,
            BloodGroup = bloodGroup,
            BloodEstablishmentId = bloodEstablishmentId,
            Email = NormalizeEmail(email),
        };
        donor.EnsureEligibleAge(today, settings);
        return donor;
    }

    public void Update(string firstName, string lastName, string? email, DateOnly dateOfBirth, BloodGroup bloodGroup,
        DateOnly today, DonationSettings settings)
    {
        EnsureNameGiven(firstName, lastName);
        var changesLockedFields = dateOfBirth != DateOfBirth || bloodGroup != BloodGroup;
        if (changesLockedFields && _donations.Count > 0)
            throw new RuleViolationException(RuleCodes.DonorLockedAfterDonation, "Donor details are locked",
                $"The donor has {_donations.Count} donation(s); their blood units carry the donor's blood group.");

        if (changesLockedFields) EnsureEligibleAge(dateOfBirth, today, settings);

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = NormalizeEmail(email);
        DateOfBirth = dateOfBirth;
        BloodGroup = bloodGroup;
    }

    public Eligibility EligibilityOn(DateOnly date, DonationSettings settings) =>
        EligibilityRule.Evaluate(DateOfBirth, _donations.Select(d => d.Date), date, settings);

    public int AgeOn(DateOnly date) => Age(DateOfBirth, date);

    public void EnsureEligibleAge(DateOnly date, DonationSettings settings) =>
        EnsureEligibleAge(DateOfBirth, date, settings);

    public void EnsureCanDonate(DateOnly date, IEnumerable<DateOnly> otherDonationDates, DonationSettings settings,
        DateOnly today)
    {
        if (date > today)
            throw new RuleViolationException(RuleCodes.P2FutureDonationDate, "Donation date is in the future",
                $"A donation cannot be recorded on {date:yyyy-MM-dd}, today is {today:yyyy-MM-dd}.");

        var others = otherDonationDates.ToList();
        switch (EligibilityRule.Evaluate(DateOfBirth, others, date, settings))
        {
            case Eligibility.AgeDeferral:
                throw AgeDeferral(DateOfBirth, date, settings);
            case Eligibility.IntervalDeferral:
                var nearest = others.Min(d => Math.Abs(d.DayNumber - date.DayNumber));
                throw new RuleViolationException(RuleCodes.P2DonationInterval, "Donor is deferred",
                    $"Only {nearest} days since the last donation, the minimum is {settings.MinIntervalDays}.");
        }
    }

    private static void EnsureEligibleAge(DateOnly dateOfBirth, DateOnly date, DonationSettings settings)
    {
        if (EligibilityRule.Evaluate(dateOfBirth, [], date, settings) == Eligibility.AgeDeferral)
            throw AgeDeferral(dateOfBirth, date, settings);
    }

    private static RuleViolationException AgeDeferral(DateOnly dateOfBirth, DateOnly date, DonationSettings settings) =>
        new(RuleCodes.P2DonorAge, "Donor does not meet the age requirement",
            $"The donor is {Age(dateOfBirth, date)} years old, allowed is {settings.MinAge} to {settings.MaxAge}.");

    private static int Age(DateOnly dateOfBirth, DateOnly date)
    {
        var age = date.Year - dateOfBirth.Year;
        if (date < dateOfBirth.AddYears(age)) age--;
        return age;
    }

    public Donation RecordDonation(int bloodEstablishmentId, DateOnly date, int volumeMl, DonationSettings settings,
        ShelfLifeSettings shelfLife, DateOnly today)
    {
        EnsureCanDonate(date, _donations.Select(d => d.Date), settings, today);
        var donation = new Donation(this, bloodEstablishmentId, date, volumeMl, settings, shelfLife);
        _donations.Add(donation);
        return donation;
    }

    private static void EnsureNameGiven(string firstName, string lastName)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            throw new InvalidInputException("First name and last name are required.");
    }

    private static string? NormalizeEmail(string? email) =>
        string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
}