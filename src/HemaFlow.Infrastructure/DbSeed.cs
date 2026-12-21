using HemaFlow.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Infrastructure;

public static class DbSeed
{
    public const string DemoPassword = "HemaFlow2026!";

    private static readonly string[] MaleFirstNames =
    [
        "Jan", "Peter", "Michal", "Martin", "Tomas", "Lukas", "Marek", "Juraj",
        "Stefan", "Milan", "Pavol", "Andrej", "Matej", "Roman", "Dusan"
    ];

    private static readonly string[] FemaleFirstNames =
    [
        "Maria", "Jana", "Eva", "Anna", "Zuzana", "Katarina", "Lucia", "Martina",
        "Monika", "Veronika", "Ivana", "Petra", "Simona", "Barbora", "Dominika"
    ];

    private static readonly (string Male, string Female)[] LastNames =
    [
        ("Novak", "Novakova"), ("Horvath", "Horvathova"), ("Kovac", "Kovacova"), ("Varga", "Vargova"),
        ("Toth", "Tothova"), ("Nagy", "Nagyova"), ("Balaz", "Balazova"), ("Molnar", "Molnarova"),
        ("Szabo", "Szabova"), ("Lukac", "Lukacova"), ("Polak", "Polakova"), ("Kollar", "Kollarova"),
        ("Hudak", "Hudakova"), ("Oravec", "Oravcova"), ("Simko", "Simkova"), ("Benko", "Benkova"),
        ("Cerny", "Cerna"), ("Biely", "Biela"), ("Kral", "Kralova"), ("Sedlak", "Sedlakova"),
        ("Krajci", "Krajcova"), ("Gajdos", "Gajdosova"), ("Baran", "Baranova"), ("Hornak", "Hornakova"),
        ("Fabian", "Fabianova"), ("Jurik", "Jurikova"), ("Durica", "Duricova"), ("Michalik", "Michalikova"),
        ("Kuchar", "Kucharova"), ("Pavlik", "Pavlikova")
    ];

    private static readonly int[] Volumes = [450, 470, 430, 460, 440];

    private static readonly (string Group, int Count)[] BratislavaStock =
    [
        ("O+", 12), ("O-", 5), ("A+", 13), ("A-", 5), ("B+", 6), ("B-", 3), ("AB+", 3), ("AB-", 3)
    ];

    private static readonly (string Group, int Count)[] KosiceStock =
    [
        ("O+", 11), ("O-", 5), ("A+", 12), ("A-", 4), ("B+", 7), ("B-", 3), ("AB+", 3), ("AB-", 3)
    ];

    private static readonly string[] AllGroups = ["O+", "O-", "A+", "A-", "B+", "B-", "AB+", "AB-"];

    public static async Task SeedAsync(HemaFlowDbContext db, TimeProvider time, DonationSettings settings,
        ShelfLifeSettings shelfLife, CancellationToken ct = default)
    {
        if (await db.BloodEstablishments.AnyAsync(ct)) return;

        var today = time.Today();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var bratislava = new BloodEstablishment("Transfuzna stanica Bratislava", "Bratislava", "BA");
        var kosice = new BloodEstablishment("Transfuzna stanica Kosice", "Kosice", "KE");
        db.BloodEstablishments.AddRange(bratislava, kosice);
        await db.SaveChangesAsync(ct);

        var hospitalBratislava = new Hospital("Nemocnica Bratislava", "Bratislava", "NBA", bratislava.Id);
        var hospitalMartin = new Hospital("Nemocnica Martin", "Martin", "NMT", bratislava.Id);
        var hospitalKosice = new Hospital("Nemocnica Kosice", "Kosice", "NKE", kosice.Id);
        db.Hospitals.AddRange(hospitalBratislava, hospitalMartin, hospitalKosice);
        await db.SaveChangesAsync(ct);

        var seeder = new Seeder(db, settings, shelfLife, today);

        seeder.AddStockDonors(bratislava.Id, BratislavaStock);
        seeder.AddStockDonors(kosice.Id, KosiceStock);
        seeder.AddDonorsWithoutDonation(bratislava.Id, 7);
        seeder.AddDonorsWithoutDonation(kosice.Id, 7);
        seeder.AddEdgeCaseDonors(bratislava.Id, kosice.Id);

        var twoMonthsAgo = new DateOnly(today.Year, today.Month, 1).AddMonths(-2);
        var lastMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);

        var bratislavaHistory = new[]
        {
            seeder.AddReleasedDonation(bratislava.Id, "A+", twoMonthsAgo.AddDays(2)),
            seeder.AddReleasedDonation(bratislava.Id, "A+", twoMonthsAgo.AddDays(2)),
            seeder.AddReleasedDonation(bratislava.Id, "A-", twoMonthsAgo.AddDays(2))
        };
        var kosiceHistory = new[]
        {
            seeder.AddReleasedDonation(kosice.Id, "O+", twoMonthsAgo.AddDays(20)),
            seeder.AddReleasedDonation(kosice.Id, "O-", twoMonthsAgo.AddDays(20))
        };

        await db.SaveChangesAsync(ct);

        IssueHistorical(db, BloodRequest.Create(hospitalMartin.Id, bratislava.Id, ComponentType.RedCells,
                BloodGroup.Parse("A+"), 3, Priority.Routine, "Planovana operacia kolena",
                At(twoMonthsAgo.AddDays(9), 9)),
            UnitsOf(bratislavaHistory, ComponentType.RedCells), new RedCellCompatibility(),
            At(twoMonthsAgo.AddDays(9), 11), At(twoMonthsAgo.AddDays(10), 8, 30));

        IssueHistorical(db, BloodRequest.Create(hospitalKosice.Id, kosice.Id, ComponentType.Plasma,
                BloodGroup.Parse("O-"), 2, Priority.Urgent, "Korekcia koagulopatie po operacii",
                At(twoMonthsAgo.AddDays(24), 14)),
            UnitsOf(kosiceHistory, ComponentType.Plasma), new PlasmaCompatibility(),
            At(twoMonthsAgo.AddDays(24), 14, 30), At(twoMonthsAgo.AddDays(24), 16));

        IssueHistorical(db, BloodRequest.Create(hospitalKosice.Id, kosice.Id, ComponentType.RedCells,
                BloodGroup.Parse("O+"), 2, Priority.Routine, "Transfuzia pri chemoterapii",
                At(lastMonth.AddDays(4), 10)),
            UnitsOf(kosiceHistory, ComponentType.RedCells), new RedCellCompatibility(),
            At(lastMonth.AddDays(4), 12), At(lastMonth.AddDays(5), 9));

        IssueHistorical(db, BloodRequest.Create(hospitalBratislava.Id, bratislava.Id, ComponentType.Plasma,
                BloodGroup.Parse("A+"), 3, Priority.Routine, "Planovana plazmafereza",
                At(lastMonth.AddDays(11), 8)),
            UnitsOf(bratislavaHistory, ComponentType.Plasma), new PlasmaCompatibility(),
            At(lastMonth.AddDays(11), 9), At(lastMonth.AddDays(12), 7, 45));

        db.BloodRequests.Add(BloodRequest.Create(hospitalMartin.Id, bratislava.Id, ComponentType.RedCells,
            BloodGroup.Parse("B+"), 2, Priority.Routine, "Planovana operacia bedroveho klbu",
            At(today.AddDays(-1), 13)));

        db.BloodRequests.Add(BloodRequest.Create(hospitalKosice.Id, kosice.Id, ComponentType.RedCells,
            BloodGroup.Parse("O-"), 2, Priority.Urgent, "Akutne krvacanie po porode",
            At(today.AddDays(-1), 21, 40)));

        var onHold = BloodRequest.Create(hospitalBratislava.Id, bratislava.Id, ComponentType.RedCells,
            BloodGroup.Parse("O-"), 8, Priority.Routine, "Planovana operacia, cakame na doplnenie zasob O-",
            At(today.AddDays(-2), 10));
        onHold.PutOnHold(HoldReason.Shortage);
        db.BloodRequests.Add(onHold);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public static async Task SeedUserAccountsAsync(HemaFlowDbContext db, IPasswordHasher<UserAccount> hasher,
        CancellationToken ct = default)
    {
        if (await db.UserAccounts.AnyAsync(ct)) return;

        var establishments = await db.BloodEstablishments.ToDictionaryAsync(e => e.Code, e => e.Id, ct);
        var hospitals = await db.Hospitals.ToDictionaryAsync(h => h.Code, h => h.Id, ct);

        UserAccount[] accounts =
        [
            UserAccount.CreateLabTechnician("laborant1.ba@hemaflow.local", establishments["BA"]),
            UserAccount.CreateLabTechnician("laborant2.ba@hemaflow.local", establishments["BA"]),
            UserAccount.CreateLabTechnician("laborant.ke@hemaflow.local", establishments["KE"]),
            UserAccount.CreateHospitalUser("nemocnica.ba@hemaflow.local", hospitals["NBA"]),
            UserAccount.CreateHospitalUser("nemocnica.mt@hemaflow.local", hospitals["NMT"]),
            UserAccount.CreateHospitalUser("nemocnica.ke@hemaflow.local", hospitals["NKE"]),
        ];
        foreach (var account in accounts) account.SetPasswordHash(hasher.HashPassword(account, DemoPassword));

        db.UserAccounts.AddRange(accounts);
        await db.SaveChangesAsync(ct);
    }

    private static void IssueHistorical(HemaFlowDbContext db, BloodRequest request, IEnumerable<BloodUnit> units,
        IComponentCompatibility compatibility, DateTimeOffset allocatedAt, DateTimeOffset issuedAt)
    {
        foreach (var unit in units) unit.AllocateTo(request, compatibility, allocatedAt);
        request.CompleteAllocation();
        request.Issue(issuedAt);
        db.BloodRequests.Add(request);
    }

    private static IEnumerable<BloodUnit> UnitsOf(IEnumerable<Donation> donations, ComponentType componentType) =>
        donations.Select(d => d.Units.Single(u => u.ComponentType == componentType));

    private static DateTimeOffset At(DateOnly date, int hour, int minute = 0) =>
        SlovakTime.StartOfDay(date).AddHours(hour).AddMinutes(minute);

    private sealed class Seeder(HemaFlowDbContext db, DonationSettings settings, ShelfLifeSettings shelfLife,
        DateOnly today)
    {
        private int _index;

        public void AddStockDonors(int establishmentId, IEnumerable<(string Group, int Count)> stock)
        {
            foreach (var (group, count) in stock)
            {
                for (var i = 0; i < count; i++)
                {
                    var n = _index;
                    var donor = RegisterGenerated(establishmentId, group, n % 3 != 2);
                    Release(Donate(donor, today.AddDays(-(3 + n * 5 % 36)), Volumes[n % Volumes.Length]));
                }
            }
        }

        public void AddDonorsWithoutDonation(int establishmentId, int count)
        {
            for (var i = 0; i < count; i++)
                RegisterGenerated(establishmentId, AllGroups[(i * 3 + establishmentId) % AllGroups.Length], i % 2 == 0);
        }

        public Donation AddReleasedDonation(int establishmentId, string group, DateOnly date)
        {
            var donor = RegisterGenerated(establishmentId, group, true);
            var donation = Donate(donor, date, 450);
            Release(donation);
            return donation;
        }

        public void AddEdgeCaseDonors(int bratislavaId, int kosiceId)
        {
            var hruby = Register("Peter", "Hruby", today.AddYears(-41).AddDays(-75), "A+", bratislavaId,
                "peter.hruby@example.sk", today);
            Release(Donate(hruby, today.AddDays(-89), 450));

            var zelenakova = Register("Maria", "Zelenakova", today.AddYears(-33).AddDays(-140), "O+", kosiceId,
                "maria.zelenakova@example.sk", today);
            Release(Donate(zelenakova, today.AddDays(-90), 450));

            var bielik = Register("Tomas", "Bielik", today.AddYears(-27).AddDays(-12), "B-", bratislavaId,
                "tomas.bielik@example.sk", today);
            Donate(bielik, today.AddDays(-1), 460);

            var mrazova = Register("Zuzana", "Mrazova", today.AddYears(-46).AddDays(-210), "AB+", kosiceId,
                null, today);
            Release(Donate(mrazova, today.AddDays(-45), 450));

            var sokol = Register("Martin", "Sokol", today.AddYears(-38).AddDays(-30), "O-", bratislavaId,
                "martin.sokol@example.sk", today);
            var sokolDonation = Donate(sokol, today.AddDays(-20), 450);
            Release(sokolDonation);
            sokolDonation.Units.Single(u => u.ComponentType == ComponentType.RedCells)
                .Discard("Poskodeny vak pri centrifugacii");

            var starosta = Register("Jozef", "Starosta", today.AddYears(-(settings.MaxAge + 1)).AddDays(-40), "A-",
                kosiceId, null, today.AddYears(-3));
            Release(Donate(starosta, today.AddDays(-200), 450));
        }

        private Donor RegisterGenerated(int establishmentId, string group, bool withEmail)
        {
            var n = _index++;
            var female = n % 2 == 1;
            var j = n / 2;
            var firstNames = female ? FemaleFirstNames : MaleFirstNames;
            var firstName = firstNames[j % firstNames.Length];
            var lastNames = LastNames[(j + j / firstNames.Length) % LastNames.Length];
            var lastName = female ? lastNames.Female : lastNames.Male;
            var dateOfBirth = today.AddYears(-(19 + n * 7 % 42)).AddDays(-(n * 37 % 365));
            var email = withEmail ? $"{firstName}.{lastName}{n}@example.sk" : null;
            return Register(firstName, lastName, dateOfBirth, group, establishmentId, email, today);
        }

        private Donor Register(string firstName, string lastName, DateOnly dateOfBirth, string group,
            int establishmentId, string? email, DateOnly registeredOn)
        {
            var donor = Donor.Register(firstName, lastName, dateOfBirth, BloodGroup.Parse(group), establishmentId,
                email, registeredOn, settings);
            db.Donors.Add(donor);
            return donor;
        }

        private Donation Donate(Donor donor, DateOnly date, int volumeMl) =>
            donor.RecordDonation(donor.BloodEstablishmentId, date, volumeMl, settings, shelfLife, today);

        private static void Release(Donation donation) =>
            donation.RecordTestResult(true, "Vysetrenia v norme", At(donation.Date.AddDays(1), 10));
    }
}