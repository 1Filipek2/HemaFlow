using HemaFlow.Application;
using HemaFlow.Application.Dto;
using HemaFlow.Domain;

namespace HemaFlow.Tests;

public class VersioningTests
{
    [Fact]
    public void T48_SameVersionIsAcceptedAndNotChanged()
    {
        var entity = new FakeVersioned { Id = 7, Version = 42 };

        entity.EnsureVersion(42);

        Assert.Equal(42u, entity.Version);
    }

    [Theory]
    [InlineData(41u)]
    [InlineData(43u)]
    public void T49_DifferentVersionIsRejected(uint expectedVersion)
    {
        var entity = new FakeVersioned { Id = 7, Version = 42 };

        var ex = Assert.Throws<StaleVersionException>(() => entity.EnsureVersion(expectedVersion));

        Assert.Equal("FakeVersioned with id 7 was changed by someone else. Load it again and repeat the change.",
            ex.Message);
        Assert.Equal(42u, ex.CurrentVersion);
    }

    [Fact]
    public void T50_UnsavedDonorAcceptsVersionZero()
    {
        var donor = TestData.CreateDonor();

        donor.EnsureVersion(0);

        Assert.Equal(0u, donor.Version);
    }

    [Fact]
    public void T50_UnsavedDonorRejectsOtherVersion()
    {
        var donor = TestData.CreateDonor();

        var ex = Assert.Throws<StaleVersionException>(() => donor.EnsureVersion(5));

        Assert.StartsWith("Donor with id 0", ex.Message);
        Assert.Equal(0u, ex.CurrentVersion);
    }

    [Fact]
    public void T51_UnsavedBloodRequestAcceptsVersionZero()
    {
        var request = TestData.RedCellRequest("A+");

        request.EnsureVersion(0);

        Assert.Equal(0u, request.Version);
    }

    [Fact]
    public void T51_UnsavedBloodRequestRejectsOtherVersion()
    {
        var request = TestData.RedCellRequest("A+");

        var ex = Assert.Throws<StaleVersionException>(() => request.EnsureVersion(1));

        Assert.StartsWith("BloodRequest with id 0", ex.Message);
        Assert.Equal(0u, ex.CurrentVersion);
    }

    [Fact]
    public void T52_DonorResponseReturnsGivenVersion()
    {
        IVersionedResponse response = new DonorResponse(1, "Jana", "Kovacova", TestData.AdultDateOfBirth, "A+",
            "jana@example.com", TestData.EstablishmentA, 0, null, Eligibility.Eligible, null, 9);

        Assert.Equal(9u, response.Version);
    }

    [Fact]
    public void T52_DonationResponseReturnsGivenVersion()
    {
        IVersionedResponse response = new DonationResponse(1, 2, TestData.EstablishmentA, TestData.Today,
            TestData.DonationVolumeMl, DonationStatus.Released, TestData.Now, null, [], 9);

        Assert.Equal(9u, response.Version);
    }

    [Fact]
    public void T52_BloodRequestResponseReturnsGivenVersion()
    {
        IVersionedResponse response = new BloodRequestResponse(1, TestData.HospitalId, "Hospital",
            TestData.EstablishmentA, ComponentType.RedCells, "A+", 1, Priority.Routine, TestData.RequestNote,
            BloodRequestStatus.New, null, TestData.Now, null, [], 9);

        Assert.Equal(9u, response.Version);
    }
}
