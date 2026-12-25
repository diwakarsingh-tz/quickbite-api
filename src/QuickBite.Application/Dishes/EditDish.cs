using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;

namespace QuickBite.Application.Dishes;

/// <summary>US-06 · Edit a dish. Existing orders are untouched: they hold their own copy of name and price.</summary>
public sealed class EditDishHandler(IRestaurantRepository restaurants, IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task<DishResponse> HandleAsync(Guid restaurantId, Guid dishId, DishRequest request, CancellationToken cancellationToken)
    {
        var dish = await dishes.GetRequiredAsync(restaurants, restaurantId, dishId, cancellationToken);

        // An omitted isVegetarian keeps the current value, so Sprint 1 clients never clear it by accident.
        dish.Edit(request.Name!, request.Description, request.Price!.Value, request.Category!.Value, request.IsVegetarian ?? dish.IsVegetarian);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DishResponse.From(dish);
    }
}
