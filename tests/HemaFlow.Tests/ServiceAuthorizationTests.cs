using HemaFlow.Application;
using HemaFlow.Application.Dto;
using HemaFlow.Application.Services;
using HemaFlow.Domain;
using Microsoft.Extensions.Time.Testing;

namespace HemaFlow.Tests;

public class ServiceAuthorizationTests
{
    private const string LabTechnicianRequired =
        "The operation requires a lab technician with a blood establishment.";
    private const string HospitalUserRequired = "The operation requires a hospital user.";
    private const string NoEstablishmentOrHospital = "The user has no blood establishment or hospital.";
    private const int AnyId = 1;

    private static readonly CreateBloodRequest NewRequest =
        new(ComponentType.RedCells, "A+", 1, Priority.Routine, TestData.RequestNote);

    [Fact]
    public async Task T43_HospitalUserCannotListDonors()
    {
        var service = Donors(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ListAsync(new DonorFilter(), CancellationToken.None));

        Assert.Equal(LabTechnicianRequired, ex.Message);
    }

    [Fact]
    public async Task T43_HospitalUserCannotGetDonation()
    {
        var service = Donations(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAsync(AnyId, CancellationToken.None));

        Assert.Equal(LabTechnicianRequired, ex.Message);
    }

    [Fact]
    public async Task T43_HospitalUserCannotListBloodUnits()
    {
        var service = BloodUnits(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ListAsync(new BloodUnitFilter(), CancellationToken.None));

        Assert.Equal(LabTechnicianRequired, ex.Message);
    }

    [Fact]
    public async Task T44_HospitalUserCannotIssueBloodRequest()
    {
        var service = BloodRequests(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.IssueAsync(AnyId, CancellationToken.None));

        Assert.Equal(LabTechnicianRequired, ex.Message);
    }

    [Fact]
    public async Task T44_HospitalUserCannotAllocateBloodRequest()
    {
        var service = Allocation(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.AllocateAsync(AnyId, CancellationToken.None));

        Assert.Equal(LabTechnicianRequired, ex.Message);
    }

    [Fact]
    public async Task T45_LabTechnicianCannotCreateBloodRequest()
    {
        var service = BloodRequests(FakeCurrentUser.LabTechnician);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.CreateAsync(NewRequest, CancellationToken.None));

        Assert.Equal(HospitalUserRequired, ex.Message);
    }

    [Fact]
    public async Task T46_NobodyCannotListBloodRequests()
    {
        var service = BloodRequests(FakeCurrentUser.Nobody);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ListAsync(new BloodRequestFilter(), CancellationToken.None));

        Assert.Equal(NoEstablishmentOrHospital, ex.Message);
    }

    [Fact]
    public async Task T47_LabTechnicianPassesRoleCheckForListingDonors()
    {
        var service = Donors(FakeCurrentUser.LabTechnician);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ListAsync(new DonorFilter(), CancellationToken.None));

        Assert.Equal("Database was used.", ex.Message);
    }

    [Fact]
    public async Task T47_HospitalUserPassesRoleCheckForCreatingBloodRequest()
    {
        var service = BloodRequests(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(NewRequest, CancellationToken.None));

        Assert.Equal("Database was used.", ex.Message);
    }

    private static FakeTimeProvider Time() => new(TestData.Now);

    private static DonorService Donors(ICurrentUser user) =>
        new(new ThrowingDbContext(), user, Time(), TestData.Settings);

    private static DonationService Donations(ICurrentUser user) =>
        new(new ThrowingDbContext(), user, Time(), TestData.Settings, TestData.ShelfLife);

    private static BloodUnitService BloodUnits(ICurrentUser user) => new(new ThrowingDbContext(), user, Time());

    private static BloodRequestService BloodRequests(ICurrentUser user) => new(new ThrowingDbContext(), user, Time());

    private static AllocationService Allocation(ICurrentUser user) =>
        new(new ThrowingDbContext(), user, BloodRequests(user), [TestData.RedCells, TestData.Plasma], Time());
}
