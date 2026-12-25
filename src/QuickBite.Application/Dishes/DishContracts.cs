using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

public sealed record DishResponse(
    Guid Id, Guid RestaurantId, string Name, string? Description, decimal Price, DishCategory Category, bool IsAvailable, bool IsVegetarian)
{
    public static DishResponse From(Dish dish) =>
        new(dish.Id, dish.RestaurantId, dish.Name, dish.Description, dish.Price, dish.Category, dish.IsAvailable, dish.IsVegetarian);
}

public sealed record DishSummary(
    Guid Id, string Name, string? Description, decimal Price, DishCategory Category, bool IsAvailable, bool IsVegetarian);

public enum MenuSortField
{
    Name,
    Price,
}

public sealed record MenuCriteria(
    Guid RestaurantId,
    DishCategory? Category,
    decimal? MaxPrice,
    bool AvailableOnly,
    bool VegetarianOnly,
    MenuSortField SortBy,
    SortDirection Direction,
    int Page,
    int PageSize);

/// <summary>Write-side port for the Dish aggregate.</summary>
public interface IDishRepository
{
    /// <summary>The dish, only if it belongs to the given restaurant.</summary>
    Task<Dish?> GetAsync(Guid restaurantId, Guid dishId, CancellationToken cancellationToken);

    /// <summary>All dishes with the given ids, in one query.</summary>
    Task<IReadOnlyList<Dish>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    void Add(Dish dish);
}

/// <summary>Read-side port for dishes and menus.</summary>
public interface IDishReadService
{
    Task<DishResponse?> GetAsync(Guid restaurantId, Guid dishId, CancellationToken cancellationToken);

    Task<PagedResult<DishSummary>> ListMenuAsync(MenuCriteria criteria, CancellationToken cancellationToken);
}

internal static class DishLookup
{
    /// <summary>404 for an unknown restaurant, then 404 for a dish that is unknown or on another restaurant's menu.</summary>
    public static async Task<Dish> GetRequiredAsync(
        this IDishRepository dishes, IRestaurantRepository restaurants, Guid restaurantId, Guid dishId, CancellationToken cancellationToken)
    {
        await restaurants.EnsureExistsAsync(restaurantId, cancellationToken);
        return await dishes.GetAsync(restaurantId, dishId, cancellationToken) ?? throw new NotFoundException("Dish", dishId);
    }

    public static async Task EnsureExistsAsync(this IRestaurantRepository restaurants, Guid restaurantId, CancellationToken cancellationToken)
    {
        if (!await restaurants.ExistsAsync(restaurantId, cancellationToken))
        {
            throw new NotFoundException("Restaurant", restaurantId);
        }
    }
}
