using HemaFlow.Application;

namespace HemaFlow.Tests;

public class PagingTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(20, 1)]
    [InlineData(21, 2)]
    public void T23e_TotalPagesIsRoundedUp(int totalCount, int expectedPages)
    {
        var result = new PagedResult<string>([], 1, 20, totalCount);

        Assert.Equal(expectedPages, result.TotalPages);
    }
}
