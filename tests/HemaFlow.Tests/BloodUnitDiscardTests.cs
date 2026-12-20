using HemaFlow.Domain;

namespace HemaFlow.Tests;

public class BloodUnitDiscardTests
{
    [Fact]
    public void T36_AvailableUnitIsDiscardedWithTrimmedReason()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        Assert.Equal(BloodUnitStatus.Available, unit.Status);

        unit.Discard("  damaged bag  ");

        Assert.Equal(BloodUnitStatus.Discarded, unit.Status);
        Assert.Equal("damaged bag", unit.DiscardReason);
    }

    [Fact]
    public void T36_DiscardedUnitCannotBeDiscardedAgain()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        unit.Discard("damaged bag");

        var ex = Assert.Throws<RuleViolationException>(() => unit.Discard("other reason"));

        Assert.Equal(RuleCodes.P3InvalidStatusTransition, ex.Code);
        Assert.Equal(BloodUnitStatus.Discarded, unit.Status);
        Assert.Equal("damaged bag", unit.DiscardReason);
    }

    [Fact]
    public void T36_AllocatedUnitCannotBeDiscarded()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var request = TestData.RedCellRequest("A+");
        unit.AllocateTo(request, TestData.RedCells, TestData.Now);

        var ex = Assert.Throws<RuleViolationException>(() => unit.Discard("damaged bag"));

        Assert.Equal(RuleCodes.P3InvalidStatusTransition, ex.Code);
        Assert.Equal(BloodUnitStatus.Allocated, unit.Status);
        Assert.Null(unit.DiscardReason);
        Assert.Same(request, unit.BloodRequest);
    }

    [Fact]
    public void T36_QuarantinedUnitCannotBeDiscarded()
    {
        var unit = TestData.RedCellsOf(TestData.CollectDonation("A+", TestData.Date("2026-11-20")));

        var ex = Assert.Throws<RuleViolationException>(() => unit.Discard("damaged bag"));

        Assert.Equal(RuleCodes.P3InvalidStatusTransition, ex.Code);
        Assert.Equal(BloodUnitStatus.Quarantined, unit.Status);
        Assert.Null(unit.DiscardReason);
    }
}
