using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Dishes;
using QuickBite.Domain.Dishes;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Dishes;

internal sealed class DishReadService(QuickBiteDbContext db) : IDishReadService
{
    public Task<DishResponse?> GetAsync(Guid restaurantId, Guid dishId, CancellationToken cancellationToken) =>
        db.Set<Dish>()
            .AsNoTracking()
            .Where(d => d.Id == dishId && d.RestaurantId == restaurantId)
            .Select(d => new DishResponse(d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.Category, d.IsAvailable, d.IsVegetarian))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<PagedResult<DishSummary>> ListMenuAsync(MenuCriteria criteria, CancellationToken cancellationToken)
    {
        var query = db.Set<Dish>().AsNoTracking().Where(d => d.RestaurantId == criteria.RestaurantId);

        if (criteria.Category is not null)
        {
            query = query.Where(d => d.Category == criteria.Category);
        }

        if (criteria.MaxPrice is not null)
        {
            query = query.Where(d => d.Price <= criteria.MaxPrice);
        }

        if (criteria.AvailableOnly)
        {
            query = query.Where(d => d.IsAvailable);
        }

        if (criteria.VegetarianOnly)
        {
            query = query.Where(d => d.IsVegetarian);
        }

        query = (criteria.SortBy, criteria.Direction) switch
        {
            (MenuSortField.Price, SortDirection.Asc) => query.OrderBy(d => d.Price).ThenBy(d => d.Id),
            (MenuSortField.Price, SortDirection.Desc) => query.OrderByDescending(d => d.Price).ThenBy(d => d.Id),
            (_, SortDirection.Desc) => query.OrderByDescending(d => d.Name).ThenBy(d => d.Id),
            _ => query.OrderBy(d => d.Name).ThenBy(d => d.Id),
        };

        return query
            .Select(d => new DishSummary(d.Id, d.Name, d.Description, d.Price, d.Category, d.IsAvailable, d.IsVegetarian))
            .ToPagedResultAsync(criteria.Page, criteria.PageSize, cancellationToken);
    }
}
