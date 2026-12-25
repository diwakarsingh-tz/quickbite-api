using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Dishes;

namespace QuickBite.UnitTests.Application;

public sealed class ValidatorTests
{
    private static readonly string Chars100 = new('n', 100);
    private static readonly string Chars101 = new('n', 101);

    [Fact]
    public void US01_Restaurant_name_limit_is_100_and_city_has_none()
    {
        var validator = new CreateRestaurantValidator();

        Assert.True(validator.Validate(new CreateRestaurantRequest(Chars100, new string('c', 500))).IsValid);
        Assert.False(validator.Validate(new CreateRestaurantRequest(Chars101, "Pune")).IsValid);
        Assert.False(validator.Validate(new CreateRestaurantRequest("  ", "Pune")).IsValid);
        Assert.False(validator.Validate(new CreateRestaurantRequest("Name", null)).IsValid);
    }

    [Theory]
    [InlineData("name", "asc", true)]
    [InlineData("JoinedAt", "DESC", true)]
    [InlineData("city", null, false)]
    [InlineData(null, "up", false)]
    [InlineData(null, "1", false)]
    public void US02_Only_name_or_joinedAt_sorting_is_accepted(string? sortBy, string? direction, bool valid) =>
        Assert.Equal(valid, new ListRestaurantsValidator().Validate(new ListRestaurantsQuery { SortBy = sortBy, SortDirection = direction }).IsValid);

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(1, 100, true)]
    [InlineData(0, 20, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    public void Paging_bounds(int page, int pageSize, bool valid) =>
        Assert.Equal(valid, new ListRestaurantsValidator().Validate(new ListRestaurantsQuery { Page = page, PageSize = pageSize }).IsValid);

    [Theory]
    [InlineData("0.01", true)]
    [InlineData("10000", true)]
    [InlineData("100.50", true)]
    [InlineData("0", false)]
    [InlineData("10000.01", false)]
    [InlineData("99.999", false)]
    public void US05_Price_rules(string price, bool valid)
    {
        var request = new DishRequest("Dal", null, decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), DishCategory.MainCourse);
        Assert.Equal(valid, new DishRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void US05_Name_description_and_category_rules()
    {
        var validator = new DishRequestValidator();

        Assert.True(validator.Validate(new DishRequest(Chars100, new string('d', 500), 10m, DishCategory.Dessert)).IsValid);
        Assert.False(validator.Validate(new DishRequest(Chars101, null, 10m, DishCategory.Dessert)).IsValid);
        Assert.False(validator.Validate(new DishRequest("Dal", new string('d', 501), 10m, DishCategory.Dessert)).IsValid);
        Assert.False(validator.Validate(new DishRequest("Dal", null, 10m, null)).IsValid);
        Assert.False(validator.Validate(new DishRequest("Dal", null, null, DishCategory.Dessert)).IsValid);
    }

    [Theory]
    [InlineData("MainCourse", "price", "0.5", true)]
    [InlineData("starter", "NAME", null, true)]
    [InlineData("Snack", null, null, false)]
    [InlineData("1", null, null, false)]
    [InlineData(null, "category", null, false)]
    [InlineData(null, null, "0", false)]
    public void US08_Menu_query_rules(string? category, string? sortBy, string? maxPrice, bool valid)
    {
        var query = new ListMenuQuery
        {
            Category = category,
            SortBy = sortBy,
            MaxPrice = maxPrice is null ? null : decimal.Parse(maxPrice, System.Globalization.CultureInfo.InvariantCulture),
        };
        Assert.Equal(valid, new ListMenuValidator().Validate(query).IsValid);
    }

    [Theory]
    [InlineData("Asha Rao", "asha@example.com", "9876543210", true)]
    [InlineData("", "asha@example.com", "9876543210", false)]
    [InlineData("Asha", "not-an-email", "9876543210", false)]
    [InlineData("Asha", "asha@example.com", "98765", false)]
    [InlineData("Asha", null, "9876543210", false)]
    public void US09_Sign_up_rules(string? name, string? email, string? phone, bool valid) =>
        Assert.Equal(valid, new RegisterCustomerValidator().Validate(new RegisterCustomerRequest(name, email, phone)).IsValid);

    [Fact]
    public void US10_Order_request_rules()
    {
        var validator = new PlaceOrderValidator();
        var dish = Guid.NewGuid();
        PlaceOrderRequest Request(params PlaceOrderItem[] items) => new(Guid.NewGuid(), Guid.NewGuid(), items);

        Assert.True(validator.Validate(Request(new PlaceOrderItem(dish, 1), new PlaceOrderItem(Guid.NewGuid(), 10))).IsValid);
        Assert.False(validator.Validate(Request()).IsValid);                                                         // no dishes
        Assert.False(validator.Validate(Request([.. Enumerable.Range(0, 21).Select(_ => new PlaceOrderItem(Guid.NewGuid(), 1))])).IsValid); // 21
        Assert.True(validator.Validate(Request([.. Enumerable.Range(0, 20).Select(_ => new PlaceOrderItem(Guid.NewGuid(), 1))])).IsValid);  // 20
        Assert.False(validator.Validate(Request(new PlaceOrderItem(dish, 0))).IsValid);                              // quantity 0
        Assert.False(validator.Validate(Request(new PlaceOrderItem(dish, 11))).IsValid);                             // quantity 11
        Assert.False(validator.Validate(Request(new PlaceOrderItem(dish, 1), new PlaceOrderItem(dish, 2))).IsValid);  // same dish twice
        Assert.False(validator.Validate(new PlaceOrderRequest(Guid.Empty, Guid.NewGuid(), [new PlaceOrderItem(dish, 1)])).IsValid);
    }

    [Fact]
    public void US13_Status_request_checks_shape_only()
    {
        var validator = new AdvanceOrderStatusValidator();

        Assert.False(validator.Validate(new AdvanceOrderStatusRequest(null)).IsValid);
        // Cancelled is well formed; the domain refuses it with 409 based on the order's status.
        Assert.True(validator.Validate(new AdvanceOrderStatusRequest(QuickBite.Domain.Orders.OrderStatus.Cancelled)).IsValid);
    }

    [Fact]
    public void US16_Cancellation_reason_is_required_and_at_most_250_characters()
    {
        var validator = new CancelOrderValidator();

        Assert.True(validator.Validate(new CancelOrderRequest(new string('r', 250))).IsValid);
        Assert.False(validator.Validate(new CancelOrderRequest(new string('r', 251))).IsValid);
        Assert.False(validator.Validate(new CancelOrderRequest("   ")).IsValid);
        Assert.False(validator.Validate(new CancelOrderRequest(null)).IsValid);
    }
}
