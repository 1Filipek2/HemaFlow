using HemaFlow.Domain;

namespace HemaFlow.Tests;

public class AllocationTests
{
    private static readonly DateTimeOffset NextDay = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void T05_FefoPicksUnitsThatExpireFirstInOrder()
    {
        var dec10 = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var dec05 = TestData.RedCellUnit("A+", TestData.Date("2026-12-05"));
        var dec20 = TestData.RedCellUnit("A+", TestData.Date("2026-12-20"));
        var dec07 = TestData.RedCellUnit("A+", TestData.Date("2026-12-07"));
        var request = TestData.RedCellRequest("A+", 2);

        var selected = FefoSelection.Select([dec10, dec05, dec20, dec07], request, TestData.RedCells, TestData.Now);

        Assert.Equal(new[] { dec05, dec07 }, selected);
    }

    [Fact]
    public void T05_FefoTakesOnlyRequestedQuantity()
    {
        var dec10 = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var dec05 = TestData.RedCellUnit("A+", TestData.Date("2026-12-05"));
        var dec20 = TestData.RedCellUnit("A+", TestData.Date("2026-12-20"));
        var dec07 = TestData.RedCellUnit("A+", TestData.Date("2026-12-07"));
        BloodUnit[] candidates = [dec10, dec05, dec20, dec07];

        var one = FefoSelection.Select(candidates, TestData.RedCellRequest("A+", 1), TestData.RedCells, TestData.Now);
        var three = FefoSelection.Select(candidates, TestData.RedCellRequest("A+", 3), TestData.RedCells,
            TestData.Now);

        Assert.Equal(new[] { dec05 }, one);
        Assert.Equal(new[] { dec05, dec07, dec10 }, three);
    }

    [Fact]
    public void T05_FefoSelectionCanBeAllocatedAndCompleted()
    {
        var dec10 = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var dec05 = TestData.RedCellUnit("A+", TestData.Date("2026-12-05"));
        var dec07 = TestData.RedCellUnit("A+", TestData.Date("2026-12-07"));
        var request = TestData.RedCellRequest("A+", 2);
        var selected = FefoSelection.Select([dec10, dec05, dec07], request, TestData.RedCells, TestData.Now);

        selected[0].AllocateTo(request, TestData.RedCells, TestData.Now);
        selected[1].AllocateTo(request, TestData.RedCells, TestData.Now);
        request.CompleteAllocation();

        Assert.Equal(BloodRequestStatus.Allocated, request.Status);
        Assert.Equal(new[] { dec05, dec07 }, request.Units);
        Assert.Equal(BloodUnitStatus.Allocated, dec05.Status);
        Assert.Equal(BloodUnitStatus.Allocated, dec07.Status);
        Assert.Equal(BloodUnitStatus.Available, dec10.Status);
    }

    [Fact]
    public void T05b_SameExpiryPrefersExactPatientGroup()
    {
        var oPositive = TestData.RedCellUnit("O+", TestData.Date("2026-12-10"));
        var aPositive = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));

        var one = FefoSelection.Select([oPositive, aPositive], TestData.RedCellRequest("A+", 1), TestData.RedCells,
            TestData.Now);
        var two = FefoSelection.Select([oPositive, aPositive], TestData.RedCellRequest("A+", 2), TestData.RedCells,
            TestData.Now);

        Assert.Equal(new[] { aPositive }, one);
        Assert.Equal(new[] { aPositive, oPositive }, two);
    }

    [Fact]
    public void T05b_EarlierExpiryWinsOverExactPatientGroup()
    {
        var aPositive = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var oNegative = TestData.RedCellUnit("O-", TestData.Date("2026-12-09"));

        var selected = FefoSelection.Select([aPositive, oNegative], TestData.RedCellRequest("A+", 1),
            TestData.RedCells, TestData.Now);

        Assert.Equal(new[] { oNegative }, selected);
    }

    [Fact]
    public void T06_UnitExpiringTodayCanBeAllocated()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-01"));
        var request = TestData.RedCellRequest("A+");

        unit.AllocateTo(request, TestData.RedCells, TestData.Now);

        Assert.Equal(TestData.Date("2026-12-01"), unit.ExpiryDate);
        Assert.False(unit.IsExpired(TestData.Now));
        Assert.Equal(BloodUnitStatus.Allocated, unit.Status);
        Assert.Same(request, unit.BloodRequest);
        Assert.Same(unit, Assert.Single(request.Units));
    }

    [Fact]
    public void T06_UnitExpiredYesterdayIsRejected()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-11-30"));
        var request = TestData.RedCellRequest("A+");

        var ex = Assert.Throws<RuleViolationException>(() =>
            unit.AllocateTo(request, TestData.RedCells, TestData.Now));

        Assert.Equal(RuleCodes.P1UnitExpired, ex.Code);
        Assert.Equal(TestData.Date("2026-11-30"), unit.ExpiryDate);
        Assert.True(unit.IsExpired(TestData.Now));
        AssertNothingChanged(unit, request);
    }

    [Fact]
    public void T06_FefoSkipsUnitExpiredYesterday()
    {
        var expired = TestData.RedCellUnit("A+", TestData.Date("2026-11-30"));
        var expiresToday = TestData.RedCellUnit("A+", TestData.Date("2026-12-01"));

        var selected = FefoSelection.Select([expired, expiresToday], TestData.RedCellRequest("A+", 2),
            TestData.RedCells, TestData.Now);

        Assert.Equal(new[] { expiresToday }, selected);
    }

    [Fact]
    public void T06b_UnitExpiringTodayIsValidAt2230UtcWhichIs2330InBratislava()
    {
        var at2230Utc = new DateTimeOffset(2026, 12, 1, 22, 30, 0, TimeSpan.Zero);
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-01"));
        var request = TestData.RedCellRequest("A+");

        var selected = FefoSelection.Select([unit], request, TestData.RedCells, at2230Utc);
        unit.AllocateTo(request, TestData.RedCells, at2230Utc);

        Assert.Equal(new[] { unit }, selected);
        Assert.False(unit.IsExpired(at2230Utc));
        Assert.Equal(BloodUnitStatus.Allocated, unit.Status);
    }

    [Fact]
    public void T06b_UnitExpiringTodayIsExpiredAt2330UtcWhichIsNextDayInBratislava()
    {
        var at2330Utc = new DateTimeOffset(2026, 12, 1, 23, 30, 0, TimeSpan.Zero);
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-01"));
        var request = TestData.RedCellRequest("A+");

        var selected = FefoSelection.Select([unit], request, TestData.RedCells, at2330Utc);
        var ex = Assert.Throws<RuleViolationException>(() =>
            unit.AllocateTo(request, TestData.RedCells, at2330Utc));

        Assert.Empty(selected);
        Assert.Equal(RuleCodes.P1UnitExpired, ex.Code);
        Assert.True(unit.IsExpired(at2330Utc));
        AssertNothingChanged(unit, request);
    }

    [Fact]
    public void T06b_IssueDateIsBratislavaDate()
    {
        var at2330Utc = new DateTimeOffset(2026, 12, 1, 23, 30, 0, TimeSpan.Zero);
        var (request, _, _) = AllocatedRequest();

        request.Issue(at2330Utc);

        Assert.Equal(at2330Utc, request.IssuedAt);
        Assert.Equal(TestData.Date("2026-12-02"), request.IssueDate);
    }

    [Fact]
    public void T10_IssueOfAllocatedRequestIssuesAllUnits()
    {
        var (request, first, second) = AllocatedRequest();

        request.Issue(TestData.Now);

        Assert.Equal(BloodRequestStatus.Issued, request.Status);
        Assert.Equal(TestData.Now, request.IssuedAt);
        Assert.Equal(TestData.Date("2026-12-01"), request.IssueDate);
        Assert.Equal(BloodUnitStatus.Issued, first.Status);
        Assert.Equal(BloodUnitStatus.Issued, second.Status);
    }

    [Fact]
    public void T10_PutOnHoldAfterIssueIsRejected()
    {
        var (request, first, second) = AllocatedRequest();
        request.Issue(TestData.Now);

        var ex = Assert.Throws<RuleViolationException>(() => request.PutOnHold(HoldReason.Shortage));

        Assert.Equal(RuleCodes.P3InvalidStatusTransition, ex.Code);
        Assert.Equal(BloodRequestStatus.Issued, request.Status);
        Assert.Null(request.HoldReason);
        Assert.Equal(new[] { first, second }, request.Units);
        Assert.Equal(BloodUnitStatus.Issued, first.Status);
        Assert.Equal(BloodUnitStatus.Issued, second.Status);
    }

    [Fact]
    public void T10_CancelAfterIssueIsRejected()
    {
        var (request, first, second) = AllocatedRequest();
        request.Issue(TestData.Now);

        var ex = Assert.Throws<RuleViolationException>(() => request.Cancel(TestData.Now));

        Assert.Equal(RuleCodes.P3InvalidStatusTransition, ex.Code);
        Assert.Equal(BloodRequestStatus.Issued, request.Status);
        Assert.Equal(new[] { first, second }, request.Units);
        Assert.Equal(BloodUnitStatus.Issued, first.Status);
        Assert.Equal(BloodUnitStatus.Issued, second.Status);
        Assert.Same(request, first.BloodRequest);
        Assert.Same(request, second.BloodRequest);
    }

    [Fact]
    public void T10_PutOnHoldOfNewRequestIsAccepted()
    {
        var request = TestData.RedCellRequest("A+");

        request.PutOnHold(HoldReason.CriticalStock);

        Assert.Equal(BloodRequestStatus.OnHold, request.Status);
        Assert.Equal(HoldReason.CriticalStock, request.HoldReason);
    }

    [Fact]
    public void T10_CancelOfAllocatedRequestReturnsUnitsToAvailable()
    {
        var (request, first, second) = AllocatedRequest();

        var released = request.Cancel(TestData.Now);

        Assert.Equal(BloodRequestStatus.Cancelled, request.Status);
        Assert.Empty(request.Units);
        Assert.Equal(new[] { first, second }, released);
        Assert.Equal(BloodUnitStatus.Available, first.Status);
        Assert.Equal(BloodUnitStatus.Available, second.Status);
        Assert.Null(first.BloodRequest);
        Assert.Null(second.BloodRequest);
    }

    [Fact]
    public void T14_CompatibleUnitFromSameEstablishmentIsAllocated()
    {
        var unit = TestData.RedCellUnit("O-", TestData.Date("2026-12-10"));
        var request = TestData.RedCellRequest("A+");

        unit.AllocateTo(request, TestData.RedCells, TestData.Now);

        Assert.Equal(BloodUnitStatus.Allocated, unit.Status);
        Assert.Same(request, unit.BloodRequest);
        Assert.Same(unit, Assert.Single(request.Units));
        Assert.Equal(BloodRequestStatus.New, request.Status);
    }

    [Fact]
    public void T14_CompatiblePlasmaIsAllocatedToPlasmaRequest()
    {
        var unit = TestData.PlasmaUnit("AB+", TestData.Date("2026-12-10"));
        var request = TestData.CreateRequest(ComponentType.Plasma, TestData.Group("A+"));

        unit.AllocateTo(request, TestData.Plasma, TestData.Now);

        Assert.Equal(BloodUnitStatus.Allocated, unit.Status);
        Assert.Same(unit, Assert.Single(request.Units));
    }

    [Fact]
    public void T14_PlasmaUnitForRedCellRequestIsWrongComponentType()
    {
        var unit = TestData.PlasmaUnit("A+", TestData.Date("2026-12-10"));
        var request = TestData.RedCellRequest("A+");

        var ex = Assert.Throws<RuleViolationException>(() =>
            unit.AllocateTo(request, TestData.RedCells, TestData.Now));

        Assert.Equal(RuleCodes.P1WrongComponentType, ex.Code);
        AssertNothingChanged(unit, request);
    }

    [Fact]
    public void T14_RedCellUnitCheckedWithPlasmaRulesIsWrongComponentType()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var request = TestData.RedCellRequest("A+");

        var ex = Assert.Throws<RuleViolationException>(() =>
            unit.AllocateTo(request, TestData.Plasma, TestData.Now));

        Assert.Equal(RuleCodes.P1WrongComponentType, ex.Code);
        AssertNothingChanged(unit, request);
    }

    [Fact]
    public void T14_IncompatibleUnitIsRejected()
    {
        var unit = TestData.RedCellUnit("B+", TestData.Date("2026-12-10"));
        var request = TestData.RedCellRequest("A+");

        var ex = Assert.Throws<RuleViolationException>(() =>
            unit.AllocateTo(request, TestData.RedCells, TestData.Now));

        Assert.Equal(RuleCodes.P1IncompatibleBloodGroup, ex.Code);
        AssertNothingChanged(unit, request);
    }

    [Fact]
    public void T14_UnitFromOtherEstablishmentIsRejected()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"), TestData.EstablishmentB);
        var request = TestData.RedCellRequest("A+");

        var ex = Assert.Throws<RuleViolationException>(() =>
            unit.AllocateTo(request, TestData.RedCells, TestData.Now));

        Assert.Equal(RuleCodes.P1UnitAtOtherEstablishment, ex.Code);
        AssertNothingChanged(unit, request);
    }

    [Fact]
    public void T14_ExpiredUnitIsRejected()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-11-30"));
        var request = TestData.RedCellRequest("A+");

        var ex = Assert.Throws<RuleViolationException>(() =>
            unit.AllocateTo(request, TestData.RedCells, TestData.Now));

        Assert.Equal(RuleCodes.P1UnitExpired, ex.Code);
        AssertNothingChanged(unit, request);
    }

    [Fact]
    public void T14_UnitForFullRequestIsRejected()
    {
        var first = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var second = TestData.RedCellUnit("A+", TestData.Date("2026-12-11"));
        var request = TestData.RedCellRequest("A+");
        first.AllocateTo(request, TestData.RedCells, TestData.Now);

        var ex = Assert.Throws<RuleViolationException>(() =>
            second.AllocateTo(request, TestData.RedCells, TestData.Now));

        Assert.Equal(RuleCodes.P3InvalidStatusTransition, ex.Code);
        Assert.Equal(BloodUnitStatus.Available, second.Status);
        Assert.Null(second.BloodRequest);
        Assert.Same(first, Assert.Single(request.Units));
        Assert.Equal(BloodUnitStatus.Allocated, first.Status);
        Assert.Equal(BloodRequestStatus.New, request.Status);
    }

    [Fact]
    public void T14b_IssueWithOneExpiredUnitIsRejectedAndNothingIsIssued()
    {
        var valid = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var expiresToday = TestData.RedCellUnit("A+", TestData.Date("2026-12-01"));
        var request = TestData.RedCellRequest("A+", 2);
        valid.AllocateTo(request, TestData.RedCells, TestData.Now);
        expiresToday.AllocateTo(request, TestData.RedCells, TestData.Now);
        request.CompleteAllocation();

        var ex = Assert.Throws<RuleViolationException>(() => request.Issue(NextDay));

        Assert.Equal(RuleCodes.P1UnitExpired, ex.Code);
        Assert.Equal(BloodRequestStatus.Allocated, request.Status);
        Assert.Equal(BloodUnitStatus.Allocated, valid.Status);
        Assert.Equal(BloodUnitStatus.Allocated, expiresToday.Status);
        Assert.Equal(new[] { valid, expiresToday }, request.Units);
        Assert.Null(request.IssuedAt);
        Assert.Null(request.IssueDate);
    }

    [Fact]
    public void T14c_CompleteAllocationWithFewerUnitsIsRejected()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var request = TestData.RedCellRequest("A+", 2);
        unit.AllocateTo(request, TestData.RedCells, TestData.Now);

        var ex = Assert.Throws<RuleViolationException>(() => request.CompleteAllocation());

        Assert.Equal(RuleCodes.P1IncompleteAllocation, ex.Code);
        Assert.Equal(BloodRequestStatus.New, request.Status);
        Assert.Same(unit, Assert.Single(request.Units));
        Assert.Equal(BloodUnitStatus.Allocated, unit.Status);
    }

    [Fact]
    public void T14c_CompleteAllocationWithAllUnitsIsAccepted()
    {
        var (request, _, _) = AllocatedRequest();

        Assert.Equal(BloodRequestStatus.Allocated, request.Status);
    }

    [Theory]
    [InlineData(ComponentType.Plasma, "A+", 1, Priority.Routine)]
    [InlineData(ComponentType.RedCells, "O+", 1, Priority.Routine)]
    [InlineData(ComponentType.RedCells, "A+", 2, Priority.Routine)]
    [InlineData(ComponentType.RedCells, "A+", 1, Priority.Urgent)]
    public void T15_ChangingAllocationFieldsAfterAllocationIsRejected(ComponentType componentType,
        string patientBloodGroup, int quantity, Priority priority)
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var request = TestData.RedCellRequest("A+");
        unit.AllocateTo(request, TestData.RedCells, TestData.Now);
        request.CompleteAllocation();

        var ex = Assert.Throws<RuleViolationException>(() =>
            request.Update(componentType, TestData.Group(patientBloodGroup), quantity, priority, "changed"));

        Assert.Equal(RuleCodes.P1RequestAlreadyAllocated, ex.Code);
        Assert.Equal(BloodRequestStatus.Allocated, request.Status);
        Assert.Equal(ComponentType.RedCells, request.ComponentType);
        Assert.Equal(TestData.Group("A+"), request.PatientBloodGroup);
        Assert.Equal(1, request.Quantity);
        Assert.Equal(Priority.Routine, request.Priority);
        Assert.Equal(TestData.RequestNote, request.Note);
        Assert.Same(unit, Assert.Single(request.Units));
    }

    [Fact]
    public void T15_ChangingQuantityOfPartlyAllocatedRequestIsRejected()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var request = TestData.RedCellRequest("A+", 2);
        unit.AllocateTo(request, TestData.RedCells, TestData.Now);

        var ex = Assert.Throws<RuleViolationException>(() =>
            request.Update(ComponentType.RedCells, TestData.Group("A+"), 3, Priority.Routine, TestData.RequestNote));

        Assert.Equal(RuleCodes.P1RequestAlreadyAllocated, ex.Code);
        Assert.Equal(2, request.Quantity);
        Assert.Equal(BloodRequestStatus.New, request.Status);
    }

    [Fact]
    public void T15b_ChangingOnlyNoteAfterAllocationIsAccepted()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var request = TestData.RedCellRequest("A+");
        unit.AllocateTo(request, TestData.RedCells, TestData.Now);
        request.CompleteAllocation();

        request.Update(ComponentType.RedCells, TestData.Group("A+"), 1, Priority.Routine, "changed");

        Assert.Equal("changed", request.Note);
        Assert.Equal(BloodRequestStatus.Allocated, request.Status);
        Assert.Same(unit, Assert.Single(request.Units));
        Assert.Equal(BloodUnitStatus.Allocated, unit.Status);
    }

    [Fact]
    public void T17_QuarantinedUnitCannotBeAllocated()
    {
        var donation = TestData.CollectDonation("A+", TestData.Date("2026-11-20"));
        var unit = TestData.RedCellsOf(donation);
        var request = TestData.RedCellRequest("A+");

        var ex = Assert.Throws<RuleViolationException>(() =>
            unit.AllocateTo(request, TestData.RedCells, TestData.Now));

        Assert.Equal(RuleCodes.P3InvalidStatusTransition, ex.Code);
        Assert.Equal(BloodUnitStatus.Quarantined, unit.Status);
        Assert.Null(unit.BloodRequest);
        Assert.Empty(request.Units);
        Assert.Equal(DonationStatus.Collected, donation.Status);
    }

    [Fact]
    public void T17_FefoSkipsQuarantinedUnit()
    {
        var quarantined = TestData.RedCellsOf(TestData.CollectDonation("A+", TestData.Date("2026-11-20")));
        var available = TestData.RedCellUnit("A+", TestData.Date("2027-01-05"));

        var selected = FefoSelection.Select([quarantined, available], TestData.RedCellRequest("A+", 2),
            TestData.RedCells, TestData.Now);

        Assert.Equal(TestData.Date("2027-01-01"), quarantined.ExpiryDate);
        Assert.Equal(new[] { available }, selected);
    }

    [Fact]
    public void T17_PassedTestReleasesBothUnitsAndAllowsAllocation()
    {
        var donation = TestData.CollectDonation("A+", TestData.Date("2026-11-20"));
        var redCells = TestData.RedCellsOf(donation);
        var plasma = TestData.PlasmaOf(donation);
        var request = TestData.RedCellRequest("A+");

        donation.RecordTestResult(true, " all negative ", TestData.Now);
        redCells.AllocateTo(request, TestData.RedCells, TestData.Now);

        Assert.Equal(DonationStatus.Released, donation.Status);
        Assert.Equal(TestData.Now, donation.TestedAt);
        Assert.Equal("all negative", donation.TestNote);
        Assert.Equal(BloodUnitStatus.Allocated, redCells.Status);
        Assert.Equal(BloodUnitStatus.Available, plasma.Status);
    }

    [Fact]
    public void T17_SecondTestResultIsRejected()
    {
        var donation = TestData.CollectDonation("A+", TestData.Date("2026-11-20"));
        donation.RecordTestResult(true, "all negative", TestData.Now);

        var ex = Assert.Throws<RuleViolationException>(() =>
            donation.RecordTestResult(false, "retest", new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero)));

        Assert.Equal(RuleCodes.P3InvalidStatusTransition, ex.Code);
        Assert.Equal(DonationStatus.Released, donation.Status);
        Assert.Equal(TestData.Now, donation.TestedAt);
        Assert.Equal("all negative", donation.TestNote);
        Assert.Equal(BloodUnitStatus.Available, TestData.RedCellsOf(donation).Status);
        Assert.Equal(BloodUnitStatus.Available, TestData.PlasmaOf(donation).Status);
    }

    [Fact]
    public void T17b_FailedTestDiscardsBothUnitsAndDonation()
    {
        var donation = TestData.CollectDonation("A+", TestData.Date("2026-11-20"));
        var redCells = TestData.RedCellsOf(donation);
        var plasma = TestData.PlasmaOf(donation);

        donation.RecordTestResult(false, "reactive screening", TestData.Now);

        Assert.Equal(DonationStatus.Discarded, donation.Status);
        Assert.Equal(TestData.Now, donation.TestedAt);
        Assert.Equal(BloodUnitStatus.Discarded, redCells.Status);
        Assert.Equal(BloodUnitStatus.Discarded, plasma.Status);
        Assert.Equal("failed donation testing", redCells.DiscardReason);
        Assert.Equal("failed donation testing", plasma.DiscardReason);
    }

    [Fact]
    public void T18_UnitFromOtherEstablishmentIsRejected()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-03"), TestData.EstablishmentB);
        var request = TestData.RedCellRequest("A+");

        var ex = Assert.Throws<RuleViolationException>(() =>
            unit.AllocateTo(request, TestData.RedCells, TestData.Now));

        Assert.Equal(RuleCodes.P1UnitAtOtherEstablishment, ex.Code);
        Assert.Equal(TestData.EstablishmentB, unit.BloodEstablishmentId);
        AssertNothingChanged(unit, request);
    }

    [Fact]
    public void T18_UnitIsAllocatedToRequestOfItsOwnEstablishment()
    {
        var unit = TestData.RedCellUnit("A+", TestData.Date("2026-12-03"), TestData.EstablishmentB);
        var request = TestData.RedCellRequest("A+", 1, TestData.EstablishmentB);

        unit.AllocateTo(request, TestData.RedCells, TestData.Now);

        Assert.Equal(BloodUnitStatus.Allocated, unit.Status);
        Assert.Same(unit, Assert.Single(request.Units));
    }

    [Fact]
    public void T18_FefoDoesNotPickUnitFromOtherEstablishmentEvenIfItExpiresFirst()
    {
        var otherEstablishment = TestData.RedCellUnit("A+", TestData.Date("2026-12-03"), TestData.EstablishmentB);
        var ownEstablishment = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));

        var selected = FefoSelection.Select([otherEstablishment, ownEstablishment],
            TestData.RedCellRequest("A+", 2), TestData.RedCells, TestData.Now);

        Assert.Equal(new[] { ownEstablishment }, selected);
    }

    [Theory]
    [InlineData(Priority.Routine)]
    [InlineData(Priority.Urgent)]
    public void T21_UnknownGroupIsRejectedInCreateUnlessEmergency(Priority priority)
    {
        var ex = Assert.Throws<RuleViolationException>(() =>
            TestData.CreateRequest(ComponentType.RedCells, null, 1, priority));

        Assert.Equal(RuleCodes.P4UnknownPatientBloodGroup, ex.Code);
    }

    [Fact]
    public void T21_UnknownGroupIsAcceptedInCreateForEmergency()
    {
        var request = TestData.CreateRequest(ComponentType.RedCells, null, 1, Priority.Emergency);

        Assert.Null(request.PatientBloodGroup);
        Assert.Equal(Priority.Emergency, request.Priority);
        Assert.Equal(BloodRequestStatus.New, request.Status);
    }

    [Theory]
    [InlineData(Priority.Routine)]
    [InlineData(Priority.Urgent)]
    public void T21_UnknownGroupIsRejectedInUpdateUnlessEmergency(Priority priority)
    {
        var request = TestData.CreateRequest(ComponentType.RedCells, null, 1, Priority.Emergency);

        var ex = Assert.Throws<RuleViolationException>(() =>
            request.Update(ComponentType.RedCells, null, 1, priority, "changed"));

        Assert.Equal(RuleCodes.P4UnknownPatientBloodGroup, ex.Code);
        Assert.Equal(Priority.Emergency, request.Priority);
        Assert.Null(request.PatientBloodGroup);
        Assert.Equal(TestData.RequestNote, request.Note);
    }

    [Theory]
    [InlineData(Priority.Routine)]
    [InlineData(Priority.Urgent)]
    public void T21_ClearingKnownGroupIsRejectedInUpdateUnlessEmergency(Priority priority)
    {
        var request = TestData.CreateRequest(ComponentType.RedCells, TestData.Group("A+"), 1, priority);

        var ex = Assert.Throws<RuleViolationException>(() =>
            request.Update(ComponentType.RedCells, null, 1, priority, "changed"));

        Assert.Equal(RuleCodes.P4UnknownPatientBloodGroup, ex.Code);
        Assert.Equal(TestData.Group("A+"), request.PatientBloodGroup);
        Assert.Equal(TestData.RequestNote, request.Note);
    }

    [Fact]
    public void T21_UnknownGroupIsAcceptedInUpdateForEmergency()
    {
        var request = TestData.RedCellRequest("A+");

        request.Update(ComponentType.RedCells, null, 2, Priority.Emergency, "changed");

        Assert.Null(request.PatientBloodGroup);
        Assert.Equal(Priority.Emergency, request.Priority);
        Assert.Equal(2, request.Quantity);
    }

    [Fact]
    public void T22_CancelReturnsValidUnitAndDiscardsExpiredUnit()
    {
        var valid = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var expiresToday = TestData.RedCellUnit("A+", TestData.Date("2026-12-01"));
        var request = TestData.RedCellRequest("A+", 2);
        valid.AllocateTo(request, TestData.RedCells, TestData.Now);
        expiresToday.AllocateTo(request, TestData.RedCells, TestData.Now);
        request.CompleteAllocation();

        var released = request.Cancel(NextDay);

        Assert.Equal(new[] { valid, expiresToday }, released);
        Assert.Equal(BloodRequestStatus.Cancelled, request.Status);
        Assert.Empty(request.Units);
        Assert.Equal(BloodUnitStatus.Available, valid.Status);
        Assert.Null(valid.DiscardReason);
        Assert.Null(valid.BloodRequest);
        Assert.Equal(BloodUnitStatus.Discarded, expiresToday.Status);
        Assert.Equal("expired while allocated", expiresToday.DiscardReason);
        Assert.Null(expiresToday.BloodRequest);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TQ_ZeroOrNegativeQuantityIsRejectedInCreate(int quantity)
    {
        Assert.Throws<InvalidInputException>(() =>
            TestData.CreateRequest(ComponentType.RedCells, TestData.Group("A+"), quantity));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TQ_ZeroOrNegativeQuantityIsRejectedInUpdate(int quantity)
    {
        var request = TestData.RedCellRequest("A+", 2);

        Assert.Throws<InvalidInputException>(() =>
            request.Update(ComponentType.RedCells, TestData.Group("A+"), quantity, Priority.Routine, "changed"));

        Assert.Equal(2, request.Quantity);
        Assert.Equal(TestData.RequestNote, request.Note);
    }

    [Fact]
    public void TQ_QuantityOneIsAccepted()
    {
        var request = TestData.CreateRequest(ComponentType.RedCells, TestData.Group("A+"), 1);

        request.Update(ComponentType.RedCells, TestData.Group("A+"), 1, Priority.Routine, "changed");

        Assert.Equal(1, request.Quantity);
        Assert.Equal("changed", request.Note);
    }

    private static (BloodRequest Request, BloodUnit First, BloodUnit Second) AllocatedRequest()
    {
        var first = TestData.RedCellUnit("A+", TestData.Date("2026-12-10"));
        var second = TestData.RedCellUnit("A+", TestData.Date("2026-12-12"));
        var request = TestData.RedCellRequest("A+", 2);
        first.AllocateTo(request, TestData.RedCells, TestData.Now);
        second.AllocateTo(request, TestData.RedCells, TestData.Now);
        request.CompleteAllocation();
        return (request, first, second);
    }

    private static void AssertNothingChanged(BloodUnit unit, BloodRequest request)
    {
        Assert.Equal(BloodUnitStatus.Available, unit.Status);
        Assert.Null(unit.BloodRequest);
        Assert.Empty(request.Units);
        Assert.Equal(BloodRequestStatus.New, request.Status);
    }
}
