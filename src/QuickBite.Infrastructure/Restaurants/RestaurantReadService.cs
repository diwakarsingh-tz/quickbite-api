using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Restaurants;

internal sealed class RestaurantReadService(QuickBiteDbContext db) : IRestaurantReadService
{
    public Task<RestaurantDetailsResponse?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Set<Restaurant>()
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RestaurantDetailsResponse(
                r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt,
                // Correlated sub-select inside the same single query (US-03 AC1).
                db.Set<Dish>().Count(d => d.RestaurantId == r.Id && d.IsAvailable)))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<PagedResult<RestaurantResponse>> ListAsync(RestaurantListCriteria criteria, CancellationToken cancellationToken)
    {
        var query = db.Set<Restaurant>().AsNoTracking();

        if (criteria.City is not null)
        {
            var city = criteria.City.ToLowerInvariant();
            query = query.Where(r => r.City.ToLower() == city); // case-insensitive exact match
        }

        if (criteria.IsOpen is not null)
        {
            query = query.Where(r => r.IsOpen == criteria.IsOpen);
        }

        // Ties are broken by id so pages are stable.
        query = (criteria.SortBy, criteria.Direction) switch
        {
            (RestaurantSortField.JoinedAt, SortDirection.Asc) => query.OrderBy(r => r.JoinedAt).ThenBy(r => r.Id),
            (RestaurantSortField.JoinedAt, SortDirection.Desc) => query.OrderByDescending(r => r.JoinedAt).ThenBy(r => r.Id),
            (_, SortDirection.Desc) => query.OrderByDescending(r => r.Name).ThenBy(r => r.Id),
            _ => query.OrderBy(r => r.Name).ThenBy(r => r.Id),
        };

        return query
            .Select(r => new RestaurantResponse(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt))
            .ToPagedResultAsync(criteria.Page, criteria.PageSize, cancellationToken);
    }
}
