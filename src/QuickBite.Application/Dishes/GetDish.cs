using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;

namespace QuickBite.Application.Dishes;

/// <summary>Fetch one dish: the target of the Location header returned by US-05.</summary>
public sealed class GetDishHandler(IRestaurantRepository restaurants, IDishReadService reads)
{
    public async Task<DishResponse> HandleAsync(Guid restaurantId, Guid dishId, CancellationToken cancellationToken)
    {
        await restaurants.EnsureExistsAsync(restaurantId, cancellationToken);
        return await reads.GetAsync(restaurantId, dishId, cancellationToken) ?? throw new NotFoundException("Dish", dishId);
    }
}
