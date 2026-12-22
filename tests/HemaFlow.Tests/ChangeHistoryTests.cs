using HemaFlow.Application;
using HemaFlow.Application.Services;
using HemaFlow.Domain;
using Microsoft.Extensions.Time.Testing;

namespace HemaFlow.Tests;

public class ChangeHistoryTests
{
    private const string LabTechnicianRequired =
        "The operation requires a lab technician with a blood establishment.";
    private const string NoEstablishmentOrHospital = "The user has no blood establishment or hospital.";
    private const int AnyId = 1;

    [Fact]
    public void T57_DateIsFormattedAsIsoDate()
    {
        var change = FieldChange.Of("ExpiryDate", TestData.Date("2026-11-30"), TestData.Today);

        Assert.Equal(new FieldChange("ExpiryDate", "2026-11-30", "2026-12-01"), change);
    }

    [Fact]
    public void T57_InstantIsFormattedAsRoundTripText()
    {
        var change = FieldChange.Of("IssuedAt", TestData.Now.AddDays(-1), TestData.Now);

        Assert.Equal(
            new FieldChange("IssuedAt", "2026-11-30T10:00:00.0000000+00:00", "2026-12-01T10:00:00.0000000+00:00"),
            change);
    }

    [Fact]
    public void T57_EnumIsFormattedAsName()
    {
        var change = FieldChange.Of("Status", BloodUnitStatus.Quarantined, BloodUnitStatus.Available);

        Assert.Equal(new FieldChange("Status", "Quarantined", "Available"), change);
    }

    [Fact]
    public void T57_NumberIsFormattedAsDigits()
    {
        var change = FieldChange.Of("VolumeMl", 400, 450);

        Assert.Equal(new FieldChange("VolumeMl", "400", "450"), change);
    }

    [Fact]
    public void T57_BooleanIsFormattedAsTrueOrFalse()
    {
        var change = FieldChange.Of("IsRhDPositive", false, true);

        Assert.Equal(new FieldChange("IsRhDPositive", "False", "True"), change);
    }

    [Fact]
    public void T57_StringIsKeptWithoutChange()
    {
        var change = FieldChange.Of("Email", " Jana@example.com ", "a@example.com");

        Assert.Equal(new FieldChange("Email", " Jana@example.com ", "a@example.com"), change);
    }

    [Fact]
    public void T57_NullOldValueStaysNull()
    {
        var change = FieldChange.Of("Email", null, "a@example.com");

        Assert.Equal(new FieldChange("Email", null, "a@example.com"), change);
    }

    [Fact]
    public void T57_NullNewValueStaysNull()
    {
        var change = FieldChange.Of("Email", "a@example.com", null);

        Assert.Equal(new FieldChange("Email", "a@example.com", null), change);
    }

    [Fact]
    public void T58_EntryKeepsAllGivenValuesAndOrderOfChanges()
    {
        var entry = ChangeEntry.Create("Donor", 7, ChangeAction.Updated, 3, TestData.Now,
            [new FieldChange("LastName", "Kovacova", "Novakova"), new FieldChange("Email", null, "a@example.com")]);

        Assert.Equal("Donor", entry.EntityName);
        Assert.Equal(7, entry.EntityId);
        Assert.Equal(ChangeAction.Updated, entry.Action);
        Assert.Equal(3, entry.ChangedByUserId);
        Assert.Equal(TestData.Now, entry.ChangedAt);
        Assert.Equal(2, entry.Changes.Count);
        Assert.Equal(new FieldChange("LastName", "Kovacova", "Novakova"), entry.Changes[0]);
        Assert.Equal(new FieldChange("Email", null, "a@example.com"), entry.Changes[1]);
    }

    [Fact]
    public void T58_AddingToSourceListAfterCreateDoesNotChangeEntry()
    {
        List<FieldChange> source = [new FieldChange("VolumeMl", "400", "450")];
        var entry = ChangeEntry.Create("Donation", 7, ChangeAction.Updated, 3, TestData.Now, source);

        source.Add(new FieldChange("Email", null, "a@example.com"));

        var change = Assert.Single(entry.Changes);
        Assert.Equal(new FieldChange("VolumeMl", "400", "450"), change);
    }

    [Fact]
    public void T59_EntryWithoutSavedRecordIsRejected()
    {
        var ex = Assert.Throws<InvalidInputException>(() => CreateEntry(entityId: 0, userId: 1));

        Assert.Equal("A change entry must belong to a saved record.", ex.Message);
    }

    [Fact]
    public void T59_EntryWithoutUserIsRejected()
    {
        var ex = Assert.Throws<InvalidInputException>(() => CreateEntry(entityId: 1, userId: 0));

        Assert.Equal("A change entry must have a user.", ex.Message);
    }

    [Fact]
    public void T59_EntryWithLowestValidIdsIsAccepted()
    {
        var entry = CreateEntry(entityId: 1, userId: 1);

        Assert.Equal(1, entry.EntityId);
        Assert.Equal(1, entry.ChangedByUserId);
    }

    [Fact]
    public async Task T60_HospitalUserCannotReadDonorHistory()
    {
        var service = History(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ForDonorAsync(AnyId, new Paging(), CancellationToken.None));

        Assert.Equal(LabTechnicianRequired, ex.Message);
    }

    [Fact]
    public async Task T60_HospitalUserCannotReadDonationHistory()
    {
        var service = History(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ForDonationAsync(AnyId, new Paging(), CancellationToken.None));

        Assert.Equal(LabTechnicianRequired, ex.Message);
    }

    [Fact]
    public async Task T60_HospitalUserCannotReadBloodUnitHistory()
    {
        var service = History(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ForBloodUnitAsync(AnyId, new Paging(), CancellationToken.None));

        Assert.Equal(LabTechnicianRequired, ex.Message);
    }

    [Fact]
    public async Task T60_LabTechnicianPassesRoleCheckForDonorHistory()
    {
        var service = History(FakeCurrentUser.LabTechnician);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ForDonorAsync(AnyId, new Paging(), CancellationToken.None));

        Assert.Equal(ThrowingDbContext.Message, ex.Message);
    }

    [Fact]
    public async Task T60_LabTechnicianPassesRoleCheckForDonationHistory()
    {
        var service = History(FakeCurrentUser.LabTechnician);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ForDonationAsync(AnyId, new Paging(), CancellationToken.None));

        Assert.Equal(ThrowingDbContext.Message, ex.Message);
    }

    [Fact]
    public async Task T60_LabTechnicianPassesRoleCheckForBloodUnitHistory()
    {
        var service = History(FakeCurrentUser.LabTechnician);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ForBloodUnitAsync(AnyId, new Paging(), CancellationToken.None));

        Assert.Equal(ThrowingDbContext.Message, ex.Message);
    }

    [Fact]
    public async Task T60_LabTechnicianPassesRoleCheckForBloodRequestHistory()
    {
        var service = History(FakeCurrentUser.LabTechnician);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ForBloodRequestAsync(AnyId, new Paging(), CancellationToken.None));

        Assert.Equal(ThrowingDbContext.Message, ex.Message);
    }

    [Fact]
    public async Task T61_HospitalUserPassesRoleCheckForBloodRequestHistory()
    {
        var service = History(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ForBloodRequestAsync(AnyId, new Paging(), CancellationToken.None));

        Assert.Equal(ThrowingDbContext.Message, ex.Message);
    }

    [Fact]
    public async Task T61_NobodyCannotReadBloodRequestHistory()
    {
        var service = History(FakeCurrentUser.Nobody);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ForBloodRequestAsync(AnyId, new Paging(), CancellationToken.None));

        Assert.Equal(NoEstablishmentOrHospital, ex.Message);
    }

    private static ChangeEntry CreateEntry(int entityId, int userId) =>
        ChangeEntry.Create("Donor", entityId, ChangeAction.Created, userId, TestData.Now, []);

    private static ChangeHistoryService History(ICurrentUser user)
    {
        var db = new ThrowingDbContext();
        var time = new FakeTimeProvider(TestData.Now);
        return new ChangeHistoryService(db, user,
            new DonorService(db, user, time, TestData.Settings),
            new DonationService(db, user, time, TestData.Settings, TestData.ShelfLife),
            new BloodUnitService(db, user, time),
            new BloodRequestService(db, user, time));
    }
}
