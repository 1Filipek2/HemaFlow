using HemaFlow.Domain;

namespace HemaFlow.Tests;

public class DonorEligibilityTests
{
    [Theory]
    [InlineData("2026-09-03", "2026-12-01")]
    [InlineData("2026-12-01", "2026-09-03")]
    public void T07_DonationAfter89DaysIsRejected(string existingDate, string newDate)
    {
        var donor = TestData.CreateDonor();
        var existing = TestData.Donate(donor, TestData.Date(existingDate));

        var ex = Assert.Throws<RuleViolationException>(() => TestData.Donate(donor, TestData.Date(newDate)));

        Assert.Equal(RuleCodes.P2DonationInterval, ex.Code);
        Assert.Same(existing, Assert.Single(donor.Donations));
        Assert.Equal(TestData.Date(existingDate), existing.Date);
    }

    [Theory]
    [InlineData("2026-09-02", "2026-12-01")]
    [InlineData("2026-12-01", "2026-09-02")]
    public void T07_DonationAfter90DaysIsAccepted(string existingDate, string newDate)
    {
        var donor = TestData.CreateDonor();
        var existing = TestData.Donate(donor, TestData.Date(existingDate));

        var added = TestData.Donate(donor, TestData.Date(newDate));

        Assert.Equal(new[] { existing, added }, donor.Donations);
        Assert.Equal(TestData.Date(newDate), added.Date);
        Assert.Equal(DonationStatus.Collected, added.Status);
    }

    [Theory]
    [InlineData("2009-06-01")]
    [InlineData("2008-12-02")]
    [InlineData("1960-12-01")]
    [InlineData("1960-06-01")]
    public void T08_DonorOutsideAgeLimitsIsRejected(string dateOfBirth)
    {
        var ex = Assert.Throws<RuleViolationException>(() =>
            TestData.CreateDonor("A+", TestData.Date(dateOfBirth)));

        Assert.Equal(RuleCodes.P2DonorAge, ex.Code);
    }

    [Theory]
    [InlineData("2008-12-01", 18)]
    [InlineData("2008-06-01", 18)]
    [InlineData("1961-06-01", 65)]
    [InlineData("1960-12-02", 65)]
    public void T08_DonorWithinAgeLimitsIsAccepted(string dateOfBirth, int expectedAge)
    {
        var donor = TestData.CreateDonor("A+", TestData.Date(dateOfBirth));

        Assert.Equal(TestData.Date(dateOfBirth), donor.DateOfBirth);
        Assert.Equal(expectedAge, donor.AgeOn(TestData.Today));
    }

    [Fact]
    public void T08_DonationOnDayBefore18thBirthdayIsRejected()
    {
        var donor = TestData.CreateDonor("A+", TestData.Date("2008-12-01"));

        var ex = Assert.Throws<RuleViolationException>(() => TestData.Donate(donor, TestData.Date("2026-11-30")));

        Assert.Equal(RuleCodes.P2DonorAge, ex.Code);
        Assert.Equal(17, donor.AgeOn(TestData.Date("2026-11-30")));
        Assert.Empty(donor.Donations);
    }

    [Fact]
    public void T08_DonationOn18thBirthdayIsAccepted()
    {
        var donor = TestData.CreateDonor("A+", TestData.Date("2008-12-01"));

        var donation = TestData.Donate(donor, TestData.Date("2026-12-01"));

        Assert.Same(donation, Assert.Single(donor.Donations));
        Assert.Equal(TestData.Date("2026-12-01"), donation.Date);
    }

    [Fact]
    public void T08_DonationOn66thBirthdayIsRejected()
    {
        var donor = TestData.CreateDonor("A+", TestData.Date("1960-12-02"));

        var ex = Assert.Throws<RuleViolationException>(() => donor.RecordDonation(TestData.EstablishmentA,
            TestData.Date("2026-12-02"), TestData.DonationVolumeMl, TestData.Settings, TestData.ShelfLife,
            TestData.Date("2026-12-02")));

        Assert.Equal(RuleCodes.P2DonorAge, ex.Code);
        Assert.Empty(donor.Donations);
    }

    [Fact]
    public void T08_DonationOnLastDayAt65IsAccepted()
    {
        var donor = TestData.CreateDonor("A+", TestData.Date("1960-12-02"));

        var donation = TestData.Donate(donor, TestData.Date("2026-12-01"));

        Assert.Same(donation, Assert.Single(donor.Donations));
        Assert.Equal(65, donor.AgeOn(TestData.Date("2026-12-01")));
    }

    [Fact]
    public void T09_DonationUpdateCloserThan90DaysToAnotherDonationIsRejected()
    {
        var donor = TestData.CreateDonor();
        var first = TestData.Donate(donor, TestData.Date("2026-06-01"));
        var second = TestData.Donate(donor, TestData.Date("2026-12-01"));

        var ex = Assert.Throws<RuleViolationException>(() => second.Update(TestData.Date("2026-08-29"), 500,
            [TestData.Date("2026-06-01")], TestData.Settings, TestData.ShelfLife, TestData.Today));

        Assert.Equal(RuleCodes.P2DonationInterval, ex.Code);
        Assert.Equal(TestData.Date("2026-12-01"), second.Date);
        Assert.Equal(450, second.VolumeMl);
        Assert.Equal(TestData.Date("2027-01-12"), TestData.RedCellsOf(second).ExpiryDate);
        Assert.Equal(270, TestData.RedCellsOf(second).VolumeMl);
        Assert.Equal(TestData.Date("2027-12-01"), TestData.PlasmaOf(second).ExpiryDate);
        Assert.Equal(180, TestData.PlasmaOf(second).VolumeMl);
        Assert.Equal(TestData.Date("2026-06-01"), first.Date);
    }

    [Fact]
    public void T09_DonationUpdateExactly90DaysFromAnotherDonationIsAccepted()
    {
        var donor = TestData.CreateDonor();
        TestData.Donate(donor, TestData.Date("2026-06-01"));
        var second = TestData.Donate(donor, TestData.Date("2026-12-01"));

        second.Update(TestData.Date("2026-08-30"), 500, [TestData.Date("2026-06-01")], TestData.Settings,
            TestData.ShelfLife, TestData.Today);

        Assert.Equal(TestData.Date("2026-08-30"), second.Date);
        Assert.Equal(500, second.VolumeMl);
        Assert.Equal(TestData.Date("2026-10-11"), TestData.RedCellsOf(second).ExpiryDate);
        Assert.Equal(300, TestData.RedCellsOf(second).VolumeMl);
        Assert.Equal(TestData.Date("2027-08-30"), TestData.PlasmaOf(second).ExpiryDate);
        Assert.Equal(200, TestData.PlasmaOf(second).VolumeMl);
    }

    [Fact]
    public void T12_DonationTodayIsAccepted()
    {
        var donor = TestData.CreateDonor();

        var donation = TestData.Donate(donor, TestData.Date("2026-12-01"));

        Assert.Same(donation, Assert.Single(donor.Donations));
        Assert.Equal(TestData.Date("2026-12-01"), donation.Date);
    }

    [Fact]
    public void T12_DonationTomorrowIsRejected()
    {
        var donor = TestData.CreateDonor();

        var ex = Assert.Throws<RuleViolationException>(() => TestData.Donate(donor, TestData.Date("2026-12-02")));

        Assert.Equal(RuleCodes.P2FutureDonationDate, ex.Code);
        Assert.Empty(donor.Donations);
    }

    [Fact]
    public void T12b_DonationUpdateIntoFutureIsRejected()
    {
        var donation = TestData.CollectDonation("A+", TestData.Date("2026-11-20"));

        var ex = Assert.Throws<RuleViolationException>(() => donation.Update(TestData.Date("2026-12-02"), 450, [],
            TestData.Settings, TestData.ShelfLife, TestData.Today));

        Assert.Equal(RuleCodes.P2FutureDonationDate, ex.Code);
        Assert.Equal(TestData.Date("2026-11-20"), donation.Date);
        Assert.Equal(TestData.Date("2027-01-01"), TestData.RedCellsOf(donation).ExpiryDate);
    }

    [Fact]
    public void T12b_DonationUpdateToTodayIsAccepted()
    {
        var donation = TestData.CollectDonation("A+", TestData.Date("2026-11-20"));

        donation.Update(TestData.Date("2026-12-01"), 450, [], TestData.Settings, TestData.ShelfLife, TestData.Today);

        Assert.Equal(TestData.Date("2026-12-01"), donation.Date);
        Assert.Equal(TestData.Date("2027-01-12"), TestData.RedCellsOf(donation).ExpiryDate);
    }

    [Theory]
    [InlineData("2026-02-27", Eligibility.AgeDeferral)]
    [InlineData("2026-02-28", Eligibility.Eligible)]
    [InlineData("2074-02-27", Eligibility.Eligible)]
    [InlineData("2074-02-28", Eligibility.AgeDeferral)]
    public void T64_AgeLimitsOfDonorBornOnLeapDay(string date, Eligibility expected)
    {
        var dateOfBirth = TestData.Date("2008-02-29");

        Assert.Equal(expected, EligibilityRule.Evaluate(dateOfBirth, [], TestData.Date(date), TestData.Settings));
    }

    [Theory]
    [InlineData("0001-01-01")]
    [InlineData("0018-06-01")]
    public void T65_DonationBeforeBirthIsRejected(string date)
    {
        var donor = TestData.CreateDonor();

        var ex = Assert.Throws<RuleViolationException>(() => TestData.Donate(donor, TestData.Date(date)));

        Assert.Equal(RuleCodes.P2DonorAge, ex.Code);
        Assert.Empty(donor.Donations);
    }
}
