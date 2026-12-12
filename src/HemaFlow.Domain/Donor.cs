namespace HemaFlow.Domain;

public class Donor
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

    public static Donor Register(string firstName, string lastName, DateOnly dateOfBirth, BloodGroup bloodGroup,
        int bloodEstablishmentId, string? email)
    {
        EnsureNameGiven(firstName, lastName);
        if (bloodEstablishmentId <= 0) throw new InvalidInputException("A donor must have a home blood establishment.");
        return new Donor
        {
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            DateOfBirth = dateOfBirth,
            BloodGroup = bloodGroup,
            BloodEstablishmentId = bloodEstablishmentId,
            Email = NormalizeEmail(email)
        };
    }

    public Donation RecordDonation(int bloodEstablishmentId, DateOnly date, int volumeMl, DonationSettings settings,
        ShelfLifeSettings shelfLife)
    {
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