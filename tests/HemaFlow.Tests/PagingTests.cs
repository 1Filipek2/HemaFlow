using System.ComponentModel.DataAnnotations;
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

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(Paging.MaxPage, true)]
    [InlineData(Paging.MaxPage + 1, false)]
    public void T66_PageNumberHasLimits(int page, bool expected)
    {
        var paging = new Paging { Page = page };

        Assert.Equal(expected, Validator.TryValidateObject(paging, new ValidationContext(paging), null, true));
    }
}
