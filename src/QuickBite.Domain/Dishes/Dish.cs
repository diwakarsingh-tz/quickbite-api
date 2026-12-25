using QuickBite.Domain.Common;

namespace QuickBite.Domain.Dishes;

/// <summary>
/// A dish on one restaurant's menu. Its own aggregate root: it references its restaurant by id, so
/// editing one dish never loads a whole menu. Dishes are never deleted, only taken off sale.
/// </summary>
public sealed class Dish : Entity
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const decimal MaxPrice = 10_000m;

    /// <summary>Total digits of the price column: 10000.00 needs 7.</summary>
    public const int PricePrecision = 7;

    private Dish()
    {
    }

    private Dish(Guid id, Guid restaurantId)
        : base(id)
    {
        RestaurantId = restaurantId;
        IsAvailable = true; // US-05 AC3: a new dish is available.
    }

    public Guid RestaurantId { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public decimal Price { get; private set; }

    public DishCategory Category { get; private set; }

    public bool IsAvailable { get; private set; }

    public static Dish Create(Guid restaurantId, string name, string? description, decimal price, DishCategory category)
    {
        var dish = new Dish(Guid.CreateVersion7(), Guard.NotEmpty(restaurantId, nameof(restaurantId)));
        dish.Edit(name, description, price, category);
        return dish;
    }

    /// <summary>US-06. Orders keep their own copy of name and price, so editing never changes them.</summary>
    public void Edit(string name, string? description, decimal price, DishCategory category)
    {
        Name = Guard.RequiredText(name, nameof(name), NameMaxLength);
        Description = Guard.OptionalText(description, nameof(description), DescriptionMaxLength);
        Price = IsValidPrice(price)
            ? price
            : throw new ArgumentOutOfRangeException(nameof(price), price, "Price must be > 0, <= 10,000 and have at most 2 decimal places.");
        Category = Enum.IsDefined(category)
            ? category
            : throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown dish category.");
    }

    public void MarkAvailable() => IsAvailable = true;

    public void MarkUnavailable() => IsAvailable = false;

    public static bool IsValidPrice(decimal price) => price > 0 && price <= MaxPrice && Money.HasValidScale(price);
}
