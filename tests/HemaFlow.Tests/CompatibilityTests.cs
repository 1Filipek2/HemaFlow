using HemaFlow.Domain;

namespace HemaFlow.Tests;

public class CompatibilityTests
{
    [Theory]
    [InlineData("A+", "O-")]
    [InlineData("A+", "A+")]
    [InlineData("AB+", "B-")]
    [InlineData("O-", "O-")]
    public void T01_RedCellsAreCompatible(string recipient, string donor)
    {
        Assert.True(TestData.RedCells.IsCompatible(TestData.Group(recipient), TestData.Group(donor)));
    }

    [Theory]
    [InlineData("A+", "B+")]
    [InlineData("O+", "A+")]
    [InlineData("B-", "AB-")]
    public void T02_RedCellsWithIncompatibleAboAreRejected(string recipient, string donor)
    {
        Assert.False(TestData.RedCells.IsCompatible(TestData.Group(recipient), TestData.Group(donor)));
    }

    [Theory]
    [InlineData("O-", "O+", false)]
    [InlineData("AB-", "A+", false)]
    [InlineData("O+", "O-", true)]
    [InlineData("AB+", "A+", true)]
    public void T03_RedCellsFollowRhDRule(string recipient, string donor, bool expected)
    {
        Assert.Equal(expected, TestData.RedCells.IsCompatible(TestData.Group(recipient), TestData.Group(donor)));
    }

    [Theory]
    [InlineData("O+", "AB+", true)]
    [InlineData("O-", "AB-", true)]
    [InlineData("AB+", "O+", false)]
    [InlineData("AB-", "O-", false)]
    [InlineData("A+", "B+", false)]
    [InlineData("B+", "AB-", true)]
    [InlineData("A-", "A+", true)]
    [InlineData("O-", "O+", true)]
    [InlineData("AB+", "AB-", true)]
    public void T04_PlasmaFollowsReverseAboRuleAndIgnoresRhD(string recipient, string donor, bool expected)
    {
        Assert.Equal(expected, TestData.Plasma.IsCompatible(TestData.Group(recipient), TestData.Group(donor)));
    }

    [Fact]
    public void T04_RedCellsAbPositiveRecipientAcceptsOPositiveWhilePlasmaDoesNot()
    {
        Assert.True(TestData.RedCells.IsCompatible(TestData.Group("AB+"), TestData.Group("O+")));
        Assert.False(TestData.Plasma.IsCompatible(TestData.Group("AB+"), TestData.Group("O+")));
    }

    [Theory]
    [InlineData("O-", true)]
    [InlineData("O+", false)]
    [InlineData("A-", false)]
    [InlineData("A+", false)]
    [InlineData("B-", false)]
    [InlineData("B+", false)]
    [InlineData("AB-", false)]
    [InlineData("AB+", false)]
    public void T04b_UnknownRecipientGetsOnlyONegativeRedCells(string donor, bool expected)
    {
        Assert.Equal(expected, TestData.RedCells.IsCompatible(null, TestData.Group(donor)));
    }

    [Theory]
    [InlineData("O-", false)]
    [InlineData("O+", false)]
    [InlineData("A-", false)]
    [InlineData("A+", false)]
    [InlineData("B-", false)]
    [InlineData("B+", false)]
    [InlineData("AB-", true)]
    [InlineData("AB+", true)]
    public void T04c_UnknownRecipientGetsOnlyAbPlasma(string donor, bool expected)
    {
        Assert.Equal(expected, TestData.Plasma.IsCompatible(null, TestData.Group(donor)));
    }
}
