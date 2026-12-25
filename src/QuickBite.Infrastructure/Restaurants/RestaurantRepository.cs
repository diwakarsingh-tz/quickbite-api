using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Restaurants;

internal sealed class RestaurantRepository(QuickBiteDbContext db) : IRestaurantRepository
{
    public Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Set<Restaurant>().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Set<Restaurant>().AnyAsync(r => r.Id == id, cancellationToken);

    public void Add(Restaurant restaurant) => db.Add(restaurant);
}
