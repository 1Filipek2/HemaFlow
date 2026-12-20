using HemaFlow.Application;

namespace HemaFlow.Tests;

public class SortingTests
{
    private static readonly SortOrder NewestRequestsFirst = new("createdAt", true);

    private static readonly IQueryable<Item> Items = new[]
    {
        new Item("B1", "B", 1),
        new Item("A2", "A", 2),
        new Item("B2", "B", 2),
        new Item("A1", "A", 1),
    }.AsQueryable();

    [Theory]
    [InlineData("lastName", "lastName", false)]
    [InlineData("-dateOfBirth", "dateOfBirth", true)]
    [InlineData("BLOODGROUP", "bloodGroup", false)]
    [InlineData("-lastDonationDate", "lastDonationDate", true)]
    public void T23_ValidDonorSortIsParsed(string text, string expectedField, bool expectedDescending)
    {
        var parsed = SortOrder.TryParse(text, SortFields.Donors, out var sort);

        Assert.True(parsed);
        Assert.Equal(expectedField, sort.Field);
        Assert.Equal(expectedDescending, sort.Descending);
        Assert.True(new SortAttribute(SortableList.Donors).IsValid(text));
    }

    [Theory]
    [InlineData("firstName")]
    [InlineData("--lastName")]
    [InlineData("-")]
    [InlineData("expiryDate")]
    public void T23b_InvalidDonorSortIsRejected(string text)
    {
        Assert.False(SortOrder.TryParse(text, SortFields.Donors, out _));
        Assert.False(new SortAttribute(SortableList.Donors).IsValid(text));
    }

    [Fact]
    public void T23b_ExpiryDateIsValidSortForBloodUnits()
    {
        var parsed = SortOrder.TryParse("expiryDate", SortFields.BloodUnits, out var sort);

        Assert.True(parsed);
        Assert.Equal("expiryDate", sort.Field);
        Assert.False(sort.Descending);
        Assert.True(new SortAttribute(SortableList.BloodUnits).IsValid("expiryDate"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void T23c_EmptyBloodRequestSortIsValidAndGivesDefault(string? text)
    {
        var sort = SortOrder.ParseOrDefault(text, SortFields.BloodRequests, NewestRequestsFirst);

        Assert.True(new SortAttribute(SortableList.BloodRequests).IsValid(text));
        Assert.Equal("createdAt", sort.Field);
        Assert.True(sort.Descending);
    }

    [Theory]
    [InlineData("priority", "priority", false)]
    [InlineData("-status", "status", true)]
    [InlineData("createdAt", "createdAt", false)]
    public void T23c_ValidBloodRequestSortIsUsedInsteadOfDefault(string text, string expectedField,
        bool expectedDescending)
    {
        var sort = SortOrder.ParseOrDefault(text, SortFields.BloodRequests, NewestRequestsFirst);

        Assert.Equal(expectedField, sort.Field);
        Assert.Equal(expectedDescending, sort.Descending);
    }

    [Theory]
    [InlineData(false, new[] { "A1", "A2", "B1", "B2" })]
    [InlineData(true, new[] { "B2", "B1", "A2", "A1" })]
    public void T23d_SortByOrdersItems(bool descending, string[] expectedCodes)
    {
        var sorted = Items.SortBy(i => i.Code, descending);

        Assert.Equal(expectedCodes, sorted.Select(i => i.Code));
    }

    [Theory]
    [InlineData(false, false, new[] { "A1", "A2", "B1", "B2" })]
    [InlineData(false, true, new[] { "A2", "A1", "B2", "B1" })]
    [InlineData(true, false, new[] { "B1", "B2", "A1", "A2" })]
    [InlineData(true, true, new[] { "B2", "B1", "A2", "A1" })]
    public void T23d_ThenSortByOrdersItemsWithinSameGroup(bool groupDescending, bool numberDescending,
        string[] expectedCodes)
    {
        var sorted = Items.SortBy(i => i.Group, groupDescending).ThenSortBy(i => i.Number, numberDescending);

        Assert.Equal(expectedCodes, sorted.Select(i => i.Code));
    }

    private sealed record Item(string Code, string Group, int Number);
}
