using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;

namespace QuickBite.Infrastructure.Persistence;

public static class QueryableExtensions
{
    /// <summary>
    /// Pages any query: one COUNT, then one page of rows. The caller must apply a deterministic
    /// order first (every list breaks ties by id) so pages never overlap or skip rows.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, int page, int pageSize, CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);

        // long arithmetic: a huge page number must give an empty page, not an int overflow.
        var offset = (long)(page - 1) * pageSize;
        var items = offset >= totalCount
            ? []
            : await query.Skip((int)offset).Take(pageSize).ToListAsync(cancellationToken);

        return new PagedResult<T>(items, page, pageSize, totalCount);
    }
}
