using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

/// <summary>US-05 · Add a dish to the menu.</summary>
public sealed class AddDishHandler(IRestaurantRepository restaurants, IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task<DishResponse> HandleAsync(Guid restaurantId, DishRequest request, CancellationToken cancellationToken)
    {
        await restaurants.EnsureExistsAsync(restaurantId, cancellationToken);

        var dish = Dish.Create(restaurantId, request.Name!, request.Description, request.Price!.Value, request.Category!.Value, request.IsVegetarian ?? false);

        dishes.Add(dish);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DishResponse.From(dish);
    }
}
