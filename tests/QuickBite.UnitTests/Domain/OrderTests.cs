using System.Globalization;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.UnitTests.Domain;

public sealed class OrderTests
{
    private static decimal D(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    [Theory] // The three worked examples from the brief.
    [InlineData("320.00", "40.00", "360.00")]
    [InlineData("499.99", "40.00", "539.99")]
    [InlineData("500.00", "0.00", "500.00")]
    public void US10_Pricing_matches_the_brief(string subtotal, string fee, string total)
    {
        var order = TestData.PlacedOrder(D(subtotal));

        Assert.Equal(D(subtotal), order.Subtotal);
        Assert.Equal(D(fee), order.DeliveryFee);
        Assert.Equal(D(total), order.Total);
    }

    [Fact]
    public void US10_Lines_copy_name_and_price_and_compute_line_totals()
    {
        var restaurant = TestData.OpenRestaurant();
        var biryani = TestData.Dish(restaurant, 150m, "Biryani");
        var chai = TestData.Dish(restaurant, 40m, "Chai");

        var order = Order.Place(TestData.Customer(), restaurant,
            [new OrderItem(biryani.Id, 3), new OrderItem(chai.Id, 2)], [biryani, chai], TestData.DefaultFee, TestData.Now);

        var line = Assert.Single(order.Lines, l => l.DishId == biryani.Id);
        Assert.Equal(("Biryani", 150m, 3, 450m), (line.DishName, line.UnitPrice, line.Quantity, line.LineTotal));
        Assert.Equal(530m, order.Subtotal);
        Assert.Equal(0m, order.DeliveryFee); // 530 >= 500
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(TestData.Now, order.PlacedAt);
        Assert.Equal(TestData.Now, order.StatusChangedAt);
    }

    [Fact]
    public void US06_Editing_a_dish_after_ordering_never_changes_the_order()
    {
        var restaurant = TestData.OpenRestaurant();
        var dish = TestData.Dish(restaurant, 150m, "Biryani");
        var order = Order.Place(TestData.Customer(), restaurant, [new OrderItem(dish.Id, 1)], [dish], TestData.DefaultFee, TestData.Now);

        dish.Edit("Royal Biryani", null, 999m, dish.Category, isVegetarian: true);

        Assert.Equal(("Biryani", 150m), (order.Lines[0].DishName, order.Lines[0].UnitPrice));
        Assert.Equal(190m, order.Total);
    }

    [Fact]
    public void US10_Delivery_fee_values_come_from_the_policy()
    {
        var restaurant = TestData.OpenRestaurant();
        var dish = TestData.Dish(restaurant, 250m);

        var order = Order.Place(TestData.Customer(), restaurant, [new OrderItem(dish.Id, 1)], [dish],
            new DeliveryFeePolicy(fee: 25m, freeDeliveryThreshold: 300m), TestData.Now);

        Assert.Equal(25m, order.DeliveryFee);
        Assert.Equal(275m, order.Total);
    }

    [Fact]
    public void US10_Closed_restaurant_is_a_business_rule_violation()
    {
        var restaurant = TestData.OpenRestaurant();
        var dish = TestData.Dish(restaurant, 100m);
        restaurant.Close();

        var ex = Assert.Throws<BusinessRuleException>(() =>
            Order.Place(TestData.Customer(), restaurant, [new OrderItem(dish.Id, 1)], [dish], TestData.DefaultFee, TestData.Now));
        Assert.Contains("closed", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void US10_Every_problem_dish_is_reported_together()
    {
        var restaurant = TestData.OpenRestaurant();
        var unavailable = TestData.Dish(restaurant, 100m);
        unavailable.MarkUnavailable();
        var otherRestaurantDish = TestData.Dish(TestData.OpenRestaurant("Other"), 100m);
        var unknownId = Guid.NewGuid();

        var ex = Assert.Throws<DishesNotOrderableException>(() => Order.Place(TestData.Customer(), restaurant,
            [new OrderItem(unavailable.Id, 1), new OrderItem(otherRestaurantDish.Id, 1), new OrderItem(unknownId, 1)],
            [unavailable, otherRestaurantDish], TestData.DefaultFee, TestData.Now));

        Assert.Equal(
            [new ProblemDish(unavailable.Id, ProblemDishReason.Unavailable),
             new ProblemDish(otherRestaurantDish.Id, ProblemDishReason.NotOnMenu),
             new ProblemDish(unknownId, ProblemDishReason.NotOnMenu)],
            ex.ProblemDishes);
    }

    [Fact]
    public void US13_Moves_forward_one_step_at_a_time_and_records_the_change_time()
    {
        var order = TestData.PlacedOrder();
        var later = TestData.Now.AddMinutes(5);

        order.AdvanceTo(OrderStatus.Preparing, later);
        Assert.Equal((OrderStatus.Preparing, later), (order.Status, order.StatusChangedAt));

        order.AdvanceTo(OrderStatus.OutForDelivery, later.AddMinutes(1));
        order.AdvanceTo(OrderStatus.Delivered, later.AddMinutes(2));
        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.True(order.IsFinal);
    }

    [Theory]
    [InlineData(OrderStatus.Delivered)]      // skips steps
    [InlineData(OrderStatus.OutForDelivery)] // skips a step
    [InlineData(OrderStatus.Placed)]         // same status
    [InlineData(OrderStatus.Cancelled)]      // not on the manager's path
    public void US13_Any_other_target_from_Placed_is_a_conflict(OrderStatus target)
    {
        var order = TestData.PlacedOrder();

        Assert.Throws<ConflictException>(() => order.AdvanceTo(target, TestData.Now));
        Assert.Equal(OrderStatus.Placed, order.Status);
    }

    [Fact]
    public void US13_Going_backwards_is_a_conflict()
    {
        var order = TestData.PlacedOrder();
        order.AdvanceTo(OrderStatus.Preparing, TestData.Now);

        Assert.Throws<ConflictException>(() => order.AdvanceTo(OrderStatus.Placed, TestData.Now));
    }

    [Theory]
    [InlineData(OrderStatus.Preparing)]
    [InlineData(OrderStatus.Delivered)]
    public void US13_Final_orders_can_no_longer_change(OrderStatus target)
    {
        var cancelled = TestData.PlacedOrder();
        cancelled.Cancel("Ordered by mistake", TestData.Now);

        var ex = Assert.Throws<ConflictException>(() => cancelled.AdvanceTo(target, TestData.Now));
        Assert.Contains("can no longer change", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void US14_Placed_order_can_be_cancelled()
    {
        var order = TestData.PlacedOrder();
        var later = TestData.Now.AddMinutes(1);

        order.Cancel("  Ordered by mistake ", later);

        Assert.Equal((OrderStatus.Cancelled, later), (order.Status, order.StatusChangedAt));
        Assert.Equal(("Ordered by mistake", later), (order.CancellationReason, order.CancelledAt)); // US-16 AC2
    }

    [Fact]
    public void US14_Cancelling_after_preparation_started_is_a_conflict_that_says_why()
    {
        var order = TestData.PlacedOrder();
        order.AdvanceTo(OrderStatus.Preparing, TestData.Now);

        var ex = Assert.Throws<ConflictException>(() => order.Cancel("Too slow", TestData.Now));
        Assert.Contains("only be cancelled while it is Placed", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void US16_Orders_that_are_not_cancelled_have_no_reason_or_time()
    {
        var order = TestData.PlacedOrder();
        order.AdvanceTo(OrderStatus.Preparing, TestData.Now);

        Assert.Null(order.CancellationReason);
        Assert.Null(order.CancelledAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void US16_Cancellation_requires_a_reason(string reason) =>
        Assert.Throws<ArgumentException>(() => TestData.PlacedOrder().Cancel(reason, TestData.Now));
}
