using HemaFlow.Domain;

namespace HemaFlow.Tests;

public class RuleRegressionTests
{
    [Theory]
    [InlineData("1990-05-20", "2026-12-01", Eligibility.Eligible, true)]
    [InlineData("2008-06-01", "2026-01-15", Eligibility.AgeDeferral, false)]
    [InlineData("1961-06-01", "2027-08-01", Eligibility.AgeDeferral, false)]
    public void T30_AgeRuleGivesSameResultInEveryForm(string dateOfBirth, string date, Eligibility expected,
        bool expectedEligible)
    {
        var donor = TestData.CreateDonor("A+", TestData.Date(dateOfBirth));

        AssertEveryFormGives(donor, TestData.Date(date), expected, expectedEligible);
    }

    [Theory]
    [InlineData("2026-01-15", "2026-12-01", Eligibility.Eligible, true)]
    [InlineData("2026-09-03", "2026-12-01", Eligibility.IntervalDeferral, false)]
    [InlineData("2026-09-02", "2026-12-01", Eligibility.Eligible, true)]
    public void T30_IntervalRuleGivesSameResultInEveryForm(string donationDate, string date, Eligibility expected,
        bool expectedEligible)
    {
        var donor = TestData.CreateDonor();
        TestData.Donate(donor, TestData.Date(donationDate));

        AssertEveryFormGives(donor, TestData.Date(date), expected, expectedEligible);
    }

    [Theory]
    [InlineData("2008-12-01", "2026-11-30", Eligibility.AgeDeferral, false)]
    [InlineData("2008-12-01", "2026-12-01", Eligibility.Eligible, true)]
    [InlineData("1960-12-02", "2026-12-01", Eligibility.Eligible, true)]
    [InlineData("1960-12-02", "2026-12-02", Eligibility.AgeDeferral, false)]
    public void T30b_AgeBoundaryGivesSameResultInEveryForm(string dateOfBirth, string date, Eligibility expected,
        bool expectedEligible)
    {
        var donor = TestData.CreateDonor("A+", TestData.Date(dateOfBirth));

        AssertEveryFormGives(donor, TestData.Date(date), expected, expectedEligible);
    }

    [Theory]
    [InlineData("2026-09-03", "2026-12-01", Eligibility.IntervalDeferral, false)]
    [InlineData("2026-09-02", "2026-12-01", Eligibility.Eligible, true)]
    [InlineData("2026-09-02", "2026-06-05", Eligibility.IntervalDeferral, false)]
    [InlineData("2026-09-02", "2026-06-04", Eligibility.Eligible, true)]
    public void T30b_IntervalBoundaryGivesSameResultInEveryForm(string donationDate, string date,
        Eligibility expected, bool expectedEligible)
    {
        var donor = TestData.CreateDonor();
        TestData.Donate(donor, TestData.Date(donationDate));

        AssertEveryFormGives(donor, TestData.Date(date), expected, expectedEligible);
    }

    [Theory]
    [InlineData(ComponentType.Plasma, "A+", 2, Priority.Routine)]
    [InlineData(ComponentType.RedCells, "B+", 2, Priority.Routine)]
    [InlineData(ComponentType.RedCells, "A-", 2, Priority.Routine)]
    [InlineData(ComponentType.RedCells, "A+", 3, Priority.Routine)]
    [InlineData(ComponentType.RedCells, "A+", 2, Priority.Urgent)]
    public void T31_UpdateOfOnHoldRequestThatChangesAllocationGoesBackToNew(ComponentType componentType,
        string patientBloodGroup, int quantity, Priority priority)
    {
        var request = TestData.RedCellRequest("A+", 2);
        request.PutOnHold(HoldReason.Shortage);

        request.Update(componentType, TestData.Group(patientBloodGroup), quantity, priority, "changed");

        Assert.Equal(BloodRequestStatus.New, request.Status);
        Assert.Null(request.HoldReason);
        Assert.Equal(componentType, request.ComponentType);
        Assert.Equal(TestData.Group(patientBloodGroup), request.PatientBloodGroup);
        Assert.Equal(quantity, request.Quantity);
        Assert.Equal(priority, request.Priority);
        Assert.Equal("changed", request.Note);
    }

    [Fact]
    public void T31_UpdateOfOnHoldRequestThatChangesOnlyNoteStaysOnHold()
    {
        var request = TestData.RedCellRequest("A+", 2);
        request.PutOnHold(HoldReason.Shortage);

        request.Update(ComponentType.RedCells, TestData.Group("A+"), 2, Priority.Routine, "changed");

        Assert.Equal(BloodRequestStatus.OnHold, request.Status);
        Assert.Equal(HoldReason.Shortage, request.HoldReason);
        Assert.Equal("changed", request.Note);
    }

    [Theory]
    [InlineData(true, DonationStatus.Released)]
    [InlineData(false, DonationStatus.Discarded)]
    public void T32_UpdateOfTestedDonationIsInvalidTransitionEvenWithFutureDate(bool passed,
        DonationStatus expectedStatus)
    {
        var donation = TestData.CollectDonation("A+", TestData.Date("2026-11-20"));
        donation.RecordTestResult(passed, null, TestData.Now);

        var ex = Assert.Throws<RuleViolationException>(() => donation.Update(TestData.Date("2026-12-05"), 500, [],
            TestData.Settings, TestData.ShelfLife, TestData.Today));

        Assert.Equal(RuleCodes.P3InvalidStatusTransition, ex.Code);
        Assert.Equal(expectedStatus, donation.Status);
        Assert.Equal(TestData.Date("2026-11-20"), donation.Date);
        Assert.Equal(450, donation.VolumeMl);
    }

    [Fact]
    public void T32_UpdateOfCollectedDonationWithFutureDateIsFutureDate()
    {
        var donation = TestData.CollectDonation("A+", TestData.Date("2026-11-20"));

        var ex = Assert.Throws<RuleViolationException>(() => donation.Update(TestData.Date("2026-12-05"), 500, [],
            TestData.Settings, TestData.ShelfLife, TestData.Today));

        Assert.Equal(RuleCodes.P2FutureDonationDate, ex.Code);
        Assert.Equal(DonationStatus.Collected, donation.Status);
        Assert.Equal(TestData.Date("2026-11-20"), donation.Date);
    }

    [Fact]
    public void T33_DonorWithoutDonationsCanChangeBloodGroupAndDateOfBirth()
    {
        var donor = TestData.CreateDonor("A+");

        donor.Update("Jana", "Kovacova", "jana@example.com", TestData.Date("1985-03-10"), TestData.Group("B-"),
            TestData.Today, TestData.Settings);

        Assert.Equal(TestData.Date("1985-03-10"), donor.DateOfBirth);
        Assert.Equal(TestData.Group("B-"), donor.BloodGroup);
    }

    [Fact]
    public void T33_DonorWithoutDonationsCannotChangeDateOfBirthToUnder18()
    {
        var donor = TestData.CreateDonor("A+");

        var ex = Assert.Throws<RuleViolationException>(() => donor.Update("Eva", "Hraskova", "eva@example.com",
            TestData.Date("2008-12-02"), TestData.Group("B-"), TestData.Today, TestData.Settings));

        Assert.Equal(RuleCodes.P2DonorAge, ex.Code);
        Assert.Equal(TestData.Date("1990-05-20"), donor.DateOfBirth);
        Assert.Equal(TestData.Group("A+"), donor.BloodGroup);
        Assert.Equal("Jana", donor.FirstName);
        Assert.Equal("Kovacova", donor.LastName);
        Assert.Equal("jana@example.com", donor.Email);
    }

    [Fact]
    public void T33_DonorWithoutDonationsCanChangeDateOfBirthTo18thBirthdayToday()
    {
        var donor = TestData.CreateDonor("A+");

        donor.Update("Jana", "Kovacova", "jana@example.com", TestData.Date("2008-12-01"), TestData.Group("A+"),
            TestData.Today, TestData.Settings);

        Assert.Equal(TestData.Date("2008-12-01"), donor.DateOfBirth);
    }

    [Theory]
    [InlineData("1990-05-20", "B+")]
    [InlineData("1991-01-01", "A+")]
    public void T33b_DonorWithDonationCannotChangeBloodGroupOrDateOfBirth(string dateOfBirth, string bloodGroup)
    {
        var donor = TestData.CreateDonor("A+");
        TestData.Donate(donor, TestData.Date("2026-11-01"));

        var ex = Assert.Throws<RuleViolationException>(() => donor.Update("Eva", "Hraskova", "eva@example.com",
            TestData.Date(dateOfBirth), TestData.Group(bloodGroup), TestData.Today, TestData.Settings));

        Assert.Equal(RuleCodes.DonorLockedAfterDonation, ex.Code);
        Assert.Equal(TestData.Date("1990-05-20"), donor.DateOfBirth);
        Assert.Equal(TestData.Group("A+"), donor.BloodGroup);
        Assert.Equal("Jana", donor.FirstName);
        Assert.Equal("Kovacova", donor.LastName);
        Assert.Equal("jana@example.com", donor.Email);
    }

    [Fact]
    public void T33b_DonorWithDonationCanChangeNameAndEmail()
    {
        var donor = TestData.CreateDonor("A+");
        TestData.Donate(donor, TestData.Date("2026-11-01"));

        donor.Update(" Eva ", "Hraskova", " Eva@Example.com ", TestData.Date("1990-05-20"), TestData.Group("A+"),
            TestData.Today, TestData.Settings);

        Assert.Equal("Eva", donor.FirstName);
        Assert.Equal("Hraskova", donor.LastName);
        Assert.Equal("eva@example.com", donor.Email);
        Assert.Equal(TestData.Date("1990-05-20"), donor.DateOfBirth);
        Assert.Equal(TestData.Group("A+"), donor.BloodGroup);
    }

    [Fact]
    public void T30c_DonationBefore89DaysGivesNextEligibleDateTomorrow()
    {
        var donor = TestData.CreateDonor();
        TestData.Donate(donor, TestData.Date("2026-09-03"));

        Assert.Equal(TestData.Date("2026-12-02"), NextEligibleDate(donor));
    }

    [Fact]
    public void T30c_DonationBefore90DaysGivesNoNextEligibleDate()
    {
        var donor = TestData.CreateDonor();
        TestData.Donate(donor, TestData.Date("2026-09-02"));

        Assert.Null(NextEligibleDate(donor));
    }

    [Fact]
    public void T30c_DonorWithoutDonationsHasNoNextEligibleDate()
    {
        var donor = TestData.CreateDonor();

        Assert.Null(NextEligibleDate(donor));
    }

    [Theory]
    [InlineData("2026-06-01", "2026-11-21")]
    [InlineData("2026-11-21", "2026-06-01")]
    public void T30c_NextEligibleDateIsCountedFromLastDonation(string firstRecorded, string secondRecorded)
    {
        var donor = TestData.CreateDonor();
        TestData.Donate(donor, TestData.Date(firstRecorded));
        TestData.Donate(donor, TestData.Date(secondRecorded));

        Assert.Equal(TestData.Date("2027-02-19"), NextEligibleDate(donor));
    }

    private static DateOnly? NextEligibleDate(Donor donor) =>
        EligibilityRule.NextEligibleDateExpression(TestData.Today, TestData.Settings).Compile()(donor);

    private static void AssertEveryFormGives(Donor donor, DateOnly date, Eligibility expected, bool expectedEligible)
    {
        Assert.Equal(expected, donor.EligibilityOn(date, TestData.Settings));
        Assert.Equal(expected, EligibilityRule.AsExpression(date, TestData.Settings).Compile()(donor));
        Assert.Equal(expectedEligible, EligibilityRule.Filter(true, date, TestData.Settings).Compile()(donor));
        Assert.NotEqual(expectedEligible, EligibilityRule.Filter(false, date, TestData.Settings).Compile()(donor));
    }
}
