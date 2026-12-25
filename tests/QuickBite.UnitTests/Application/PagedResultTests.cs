using QuickBite.Application.Common;

namespace QuickBite.UnitTests.Application;

public sealed class PagedResultTests
{
    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(1, 20, 1)]
    [InlineData(20, 20, 1)]
    [InlineData(21, 20, 2)]
    public void Total_pages_rounds_up(int totalCount, int pageSize, int expected) =>
        Assert.Equal(expected, new PagedResult<int>([], 1, pageSize, totalCount).TotalPages);
}
