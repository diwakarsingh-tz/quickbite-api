using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Dishes;
using QuickBite.Domain.Dishes;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Dishes;

internal sealed class DishRepository(QuickBiteDbContext db) : IDishRepository
{
    public Task<Dish?> GetAsync(Guid restaurantId, Guid dishId, CancellationToken cancellationToken) =>
        db.Set<Dish>().FirstOrDefaultAsync(d => d.Id == dishId && d.RestaurantId == restaurantId, cancellationToken);

    public async Task<IReadOnlyList<Dish>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await db.Set<Dish>().Where(d => ids.Contains(d.Id)).ToListAsync(cancellationToken);

    public void Add(Dish dish) => db.Add(dish);
}
