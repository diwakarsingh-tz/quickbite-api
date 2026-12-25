using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Domain;

public sealed class RestaurantAndDishTests
{
    [Fact]
    public void US01_New_restaurant_starts_closed_with_joined_time_and_trimmed_values()
    {
        var restaurant = Restaurant.Onboard("  Spice Route ", " Pune ", TestData.Now);

        Assert.False(restaurant.IsOpen);
        Assert.Equal(TestData.Now, restaurant.JoinedAt);
        Assert.Equal("Spice Route", restaurant.Name);
        Assert.Equal("Pune", restaurant.City);
        Assert.NotEqual(Guid.Empty, restaurant.Id);
    }

    [Fact]
    public void US04_Open_and_close_are_idempotent()
    {
        var restaurant = Restaurant.Onboard("R", "C", TestData.Now);

        restaurant.Open();
        restaurant.Open();
        Assert.True(restaurant.IsOpen);

        restaurant.Close();
        restaurant.Close();
        Assert.False(restaurant.IsOpen);
    }

    [Fact]
    public void US05_New_dish_is_available_and_blank_description_is_null()
    {
        var dish = Dish.Create(Guid.NewGuid(), "Dal", "   ", 120m, DishCategory.MainCourse, isVegetarian: false);

        Assert.True(dish.IsAvailable);
        Assert.Null(dish.Description);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("10000.01")]
    [InlineData("99.999")]
    public void US05_Dish_guard_rejects_invalid_price(string price) =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Dish.Create(Guid.NewGuid(), "Dal", null, decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), DishCategory.MainCourse, isVegetarian: false));

    [Theory]
    [InlineData("0.01")]
    [InlineData("10000")]
    [InlineData("100.50")]
    public void US05_Price_boundaries_are_valid(string price) =>
        Assert.True(Dish.IsValidPrice(decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void US07_Dish_can_be_taken_off_sale_and_back()
    {
        var dish = Dish.Create(Guid.NewGuid(), "Dal", null, 120m, DishCategory.MainCourse, isVegetarian: false);

        dish.MarkUnavailable();
        Assert.False(dish.IsAvailable);

        dish.MarkAvailable();
        Assert.True(dish.IsAvailable);
    }

    [Fact]
    public void US15_Dish_can_be_marked_vegetarian_when_added_or_edited()
    {
        var dish = Dish.Create(Guid.NewGuid(), "Paneer Tikka", null, 240m, DishCategory.Starter, isVegetarian: true);
        Assert.True(dish.IsVegetarian);

        dish.Edit("Chicken Tikka", null, 260m, DishCategory.Starter, isVegetarian: false);
        Assert.False(dish.IsVegetarian);
    }
}
