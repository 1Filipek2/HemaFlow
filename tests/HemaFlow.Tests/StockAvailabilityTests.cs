using HemaFlow.Application;
using HemaFlow.Application.Services;
using HemaFlow.Domain;
using Microsoft.Extensions.Time.Testing;

namespace HemaFlow.Tests;

public class StockAvailabilityTests
{
    [Theory]
    [InlineData(0, StockLevel.None)]
    [InlineData(1, StockLevel.Low)]
    [InlineData(3, StockLevel.Low)]
    [InlineData(4, StockLevel.Enough)]
    [InlineData(50, StockLevel.Enough)]
    public void T62_LevelDependsOnNumberOfAvailableUnits(int availableUnits, StockLevel expected)
    {
        Assert.Equal(expected, StockLevelRule.Of(availableUnits));
    }

    [Fact]
    public async Task T63_LabTechnicianCannotReadStockAvailability()
    {
        var service = Service(FakeCurrentUser.LabTechnician);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => service.ListAsync(CancellationToken.None));

        Assert.Equal("The operation requires a hospital user.", ex.Message);
    }

    [Fact]
    public async Task T63_HospitalUserPassesRoleCheckForStockAvailability()
    {
        var service = Service(FakeCurrentUser.HospitalUser);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ListAsync(CancellationToken.None));

        Assert.Equal(ThrowingDbContext.Message, ex.Message);
    }

    private static StockAvailabilityService Service(ICurrentUser user) =>
        new(new ThrowingDbContext(), user, new FakeTimeProvider(TestData.Now));
}