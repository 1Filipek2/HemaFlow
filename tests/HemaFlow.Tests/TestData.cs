using System.Globalization;
using HemaFlow.Domain;

namespace HemaFlow.Tests;

public static class TestData
{
    public const int EstablishmentA = 1;
    public const int EstablishmentB = 2;
    public const int HospitalId = 1;
    public const int DonationVolumeMl = 450;
    public const string RequestNote = "for surgery";

    public static readonly DateOnly Today = new(2026, 12, 1);
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly AdultDateOfBirth = new(1990, 5, 20);

    public static readonly DonationSettings Settings = new();
    public static readonly ShelfLifeSettings ShelfLife = new();
    public static readonly RedCellCompatibility RedCells = new();
    public static readonly PlasmaCompatibility Plasma = new();

    public static DateOnly Date(string text) =>
        DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static BloodGroup Group(string text) => BloodGroup.Parse(text);

    public static Donor CreateDonor(string bloodGroup, DateOnly dateOfBirth, int establishmentId = EstablishmentA) =>
        Donor.Register("Jana", "Kovacova", dateOfBirth, Group(bloodGroup), establishmentId, "jana@example.com", Today,
            Settings);

    public static Donor CreateDonor(string bloodGroup = "A+", int establishmentId = EstablishmentA) =>
        CreateDonor(bloodGroup, AdultDateOfBirth, establishmentId);

    public static Donation Donate(Donor donor, DateOnly date, int establishmentId = EstablishmentA) =>
        donor.RecordDonation(establishmentId, date, DonationVolumeMl, Settings, ShelfLife, Today);

    public static Donation CollectDonation(string bloodGroup, DateOnly donationDate,
        int establishmentId = EstablishmentA) =>
        Donate(CreateDonor(bloodGroup, establishmentId), donationDate, establishmentId);

    public static Donation ReleasedDonation(string bloodGroup, DateOnly donationDate,
        int establishmentId = EstablishmentA)
    {
        var donation = CollectDonation(bloodGroup, donationDate, establishmentId);
        donation.RecordTestResult(true, null, Now);
        return donation;
    }

    public static BloodUnit RedCellsOf(Donation donation) =>
        donation.Units.Single(u => u.ComponentType == ComponentType.RedCells);

    public static BloodUnit PlasmaOf(Donation donation) =>
        donation.Units.Single(u => u.ComponentType == ComponentType.Plasma);

    public static BloodUnit RedCellUnit(string bloodGroup, DateOnly expiryDate, int establishmentId = EstablishmentA) =>
        RedCellsOf(ReleasedDonation(bloodGroup, expiryDate.AddDays(-ShelfLife.RedCellsDays), establishmentId));

    public static BloodUnit PlasmaUnit(string bloodGroup, DateOnly expiryDate, int establishmentId = EstablishmentA) =>
        PlasmaOf(ReleasedDonation(bloodGroup, expiryDate.AddDays(-ShelfLife.PlasmaDays), establishmentId));

    public static BloodRequest CreateRequest(ComponentType componentType, BloodGroup? patientBloodGroup,
        int quantity = 1, Priority priority = Priority.Routine, int establishmentId = EstablishmentA,
        string? note = RequestNote) =>
        BloodRequest.Create(HospitalId, establishmentId, componentType, patientBloodGroup, quantity, priority, note,
            Now);

    public static BloodRequest RedCellRequest(string patientBloodGroup, int quantity = 1,
        int establishmentId = EstablishmentA) =>
        CreateRequest(ComponentType.RedCells, Group(patientBloodGroup), quantity, Priority.Routine, establishmentId);
}
