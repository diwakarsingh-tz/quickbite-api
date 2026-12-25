using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

    public static DeliveryFeePolicy DefaultFee => new(40m, 500m);

    public static Restaurant OpenRestaurant(string name = "Spice Route")
    {
        var restaurant = Restaurant.Onboard(name, "Bengaluru", Now);
        restaurant.Open();
        return restaurant;
    }

    public static Dish Dish(Restaurant restaurant, decimal price, string name = "Biryani") =>
        QuickBite.Domain.Dishes.Dish.Create(restaurant.Id, name, null, price, DishCategory.MainCourse, isVegetarian: false);

    public static Customer Customer() =>
        QuickBite.Domain.Customers.Customer.Register("Asha Rao", Email.Create("asha@example.com"), "9876543210", Now);

    public static Order PlacedOrder(decimal price = 100m, int quantity = 1)
    {
        var restaurant = OpenRestaurant();
        var dish = Dish(restaurant, price);
        return Order.Place(Customer(), restaurant, [new OrderItem(dish.Id, quantity)], [dish], DefaultFee, Now);
    }
}
