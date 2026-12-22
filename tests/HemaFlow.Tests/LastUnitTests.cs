using HemaFlow.Application;
using HemaFlow.Domain;

namespace HemaFlow.Tests;

public class LastUnitTests
{
    [Fact]
    public void T53_BloodUnitTakenExceptionHasMessageWithRequestIdAndKeepsInnerException()
    {
        var inner = new InvalidOperationException("inner");

        var ex = new BloodUnitTakenException(7, inner);

        Assert.Equal("A blood unit for blood request 7 was taken by someone else. Repeat the allocation.",
            ex.Message);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void T54_UnitAllocatedToFirstRequestCannotBeAllocatedToSecondRequest()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var firstRequest = AllocatedRequest(unit);
        var secondRequest = TestData.RedCellRequest("A+");

        var ex = Assert.Throws<RuleViolationException>(() =>
            unit.AllocateTo(secondRequest, TestData.RedCells, TestData.Now));

        Assert.Equal(RuleCodes.P3InvalidStatusTransition, ex.Code);
        Assert.Equal(BloodUnitStatus.Allocated, unit.Status);
        Assert.Same(firstRequest, unit.BloodRequest);
        Assert.Same(unit, Assert.Single(firstRequest.Units));
        Assert.Empty(secondRequest.Units);
        Assert.Equal(BloodRequestStatus.New, secondRequest.Status);
    }

    [Fact]
    public void T54_TwoAvailableUnitsAreAllocatedToTwoRequests()
    {
        var firstUnit = TestData.RedCellUnit("A+", TestData.Date("2026-12-05"));
        var secondUnit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var firstRequest = TestData.RedCellRequest("A+");
        var secondRequest = TestData.RedCellRequest("A+");

        firstUnit.AllocateTo(firstRequest, TestData.RedCells, TestData.Now);
        firstRequest.CompleteAllocation();
        secondUnit.AllocateTo(secondRequest, TestData.RedCells, TestData.Now);
        secondRequest.CompleteAllocation();

        Assert.Equal(BloodRequestStatus.Allocated, firstRequest.Status);
        Assert.Equal(BloodRequestStatus.Allocated, secondRequest.Status);
        Assert.Same(firstUnit, Assert.Single(firstRequest.Units));
        Assert.Same(secondUnit, Assert.Single(secondRequest.Units));
        Assert.Same(firstRequest, firstUnit.BloodRequest);
        Assert.Same(secondRequest, secondUnit.BloodRequest);
        Assert.Equal(BloodUnitStatus.Allocated, firstUnit.Status);
        Assert.Equal(BloodUnitStatus.Allocated, secondUnit.Status);
    }

    [Fact]
    public void T55_RepeatedSelectionSkipsAllocatedUnitAndReturnsNextOne()
    {
        var dec05 = TestData.RedCellUnit("A+", TestData.Date("2026-12-05"));
        var dec10 = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        AllocatedRequest(dec05);
        var secondRequest = TestData.RedCellRequest("A+");

        var selected = FefoSelection.Select([dec10, dec05], secondRequest, TestData.RedCells, TestData.Now);

        Assert.Equal(new[] { dec10 }, selected);
    }

    [Fact]
    public void T55_SelectionWithNothingAllocatedReturnsUnitThatExpiresFirst()
    {
        var dec05 = TestData.RedCellUnit("A+", TestData.Date("2026-12-05"));
        var dec10 = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var secondRequest = TestData.RedCellRequest("A+");

        var selected = FefoSelection.Select([dec10, dec05], secondRequest, TestData.RedCells, TestData.Now);

        Assert.Equal(new[] { dec05 }, selected);
    }

    [Fact]
    public void T56_SecondRequestFindsNoUnitAndGoesOnHoldForShortage()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        AllocatedRequest(unit);
        var secondRequest = TestData.RedCellRequest("A+");

        var selected = FefoSelection.Select([unit], secondRequest, TestData.RedCells, TestData.Now);
        secondRequest.PutOnHold(HoldReason.Shortage);

        Assert.Empty(selected);
        Assert.Equal(BloodRequestStatus.OnHold, secondRequest.Status);
        Assert.Equal(HoldReason.Shortage, secondRequest.HoldReason);
    }

    [Fact]
    public void T56_OnHoldRequestIsAllocatedUnitReturnedByCancelledRequest()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var firstRequest = AllocatedRequest(unit);
        var secondRequest = TestData.RedCellRequest("A+");
        secondRequest.PutOnHold(HoldReason.Shortage);

        firstRequest.Cancel(TestData.Now);
        Assert.Equal(BloodUnitStatus.Available, unit.Status);
        Assert.Null(unit.BloodRequest);

        var selected = FefoSelection.Select([unit], secondRequest, TestData.RedCells, TestData.Now);
        Assert.Same(unit, Assert.Single(selected));

        selected[0].AllocateTo(secondRequest, TestData.RedCells, TestData.Now);
        secondRequest.CompleteAllocation();

        Assert.Equal(BloodRequestStatus.Allocated, secondRequest.Status);
        Assert.Null(secondRequest.HoldReason);
        Assert.Equal(BloodUnitStatus.Allocated, unit.Status);
        Assert.Same(secondRequest, unit.BloodRequest);
        Assert.Same(unit, Assert.Single(secondRequest.Units));
        Assert.Empty(firstRequest.Units);
    }

    private static BloodRequest AllocatedRequest(BloodUnit unit)
    {
        var request = TestData.RedCellRequest("A+");
        unit.AllocateTo(request, TestData.RedCells, TestData.Now);
        request.CompleteAllocation();
        return request;
    }
}
