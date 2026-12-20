using HemaFlow.Application.Dto;

namespace HemaFlow.Tests;

public class BloodGroupFormatTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("O-")]
    [InlineData("AB+")]
    [InlineData("ab+")]
    public void T23f_EmptyOrKnownBloodGroupIsValid(string? text)
    {
        Assert.True(new BloodGroupFormatAttribute().IsValid(text));
    }

    [Theory]
    [InlineData("C+")]
    [InlineData("A")]
    [InlineData("+")]
    [InlineData("AB")]
    public void T23f_UnknownOrIncompleteBloodGroupIsInvalid(string text)
    {
        Assert.False(new BloodGroupFormatAttribute().IsValid(text));
    }
}
