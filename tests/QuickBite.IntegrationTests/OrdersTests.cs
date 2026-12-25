using System.Globalization;
using System.Net;
using QuickBite.Application.Common;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

public sealed class OrdersTests(QuickBiteApiFactory factory) : ApiTestBase(factory)
{
    [Theory] // The brief's worked examples, end to end.
    [InlineData("320.00", "40.00", "360.00")]
    [InlineData("499.99", "40.00", "539.99")]
    [InlineData("500.00", "0.00", "500.00")]
    public async Task US10_Pricing_matches_the_brief(string subtotal, string fee, string total)
    {
        var order = await PlaceSimpleOrderAsync(decimal.Parse(subtotal, CultureInfo.InvariantCulture));

        Assert.Equal(
            (decimal.Parse(subtotal, CultureInfo.InvariantCulture), decimal.Parse(fee, CultureInfo.InvariantCulture), decimal.Parse(total, CultureInfo.InvariantCulture)),
            (order.Subtotal, order.DeliveryFee, order.Total));
    }

    [Fact]
    public async Task US10_Order_is_created_Placed_with_snapshot_lines_and_location()
    {
        var restaurant = await CreateRestaurantAsync(name: "Spice Route");
        var biryani = await AddDishAsync(restaurant.Id, 150m, "Biryani");
        var chai = await AddDishAsync(restaurant.Id, 40m, "Chai", "Beverage");
        var customer = await RegisterCustomerAsync();

        var response = await PlaceOrderAsync(customer.Id, restaurant.Id, (biryani.Id, 3), (chai.Id, 2));

        await AssertStatusAsync(response, HttpStatusCode.Created);
        var order = await ReadAsync<OrderDetailsResponse>(response);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(("Spice Route", "Asha Rao"), (order.Restaurant.Name, order.Customer.FullName));
        Assert.Equal(
            [new OrderLineResponse(biryani.Id, "Biryani", 150m, 3, 450m), new OrderLineResponse(chai.Id, "Chai", 40m, 2, 80m)],
            order.Lines);
        Assert.Equal((530m, 0m, 530m), (order.Subtotal, order.DeliveryFee, order.Total));
        Assert.Equal($"/api/orders/{order.Id}", response.Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task US06_Editing_a_dish_after_ordering_never_changes_the_order()
    {
        var order = await PlaceSimpleOrderAsync(price: 150m, quantity: 2);
        var line = order.Lines[0];

        await AssertStatusAsync(
            await PutAsync($"/api/restaurants/{order.Restaurant.Id}/dishes/{line.DishId}", new { name = "Renamed", price = 999m, category = "Dessert" }),
            HttpStatusCode.OK);
        await AssertStatusAsync(
            await PatchAsync($"/api/restaurants/{order.Restaurant.Id}/dishes/{line.DishId}/availability", new { isAvailable = false }),
            HttpStatusCode.NoContent);

        var reloaded = await ReadAsync<OrderDetailsResponse>(await Client.GetAsync($"/api/orders/{order.Id}"));
        Assert.Equal(line, reloaded.Lines.Single());
        Assert.Equal((300m, 40m, 340m), (reloaded.Subtotal, reloaded.DeliveryFee, reloaded.Total));
    }

    [Fact]
    public async Task US10_Closed_restaurant_returns_422_and_no_order_is_saved()
    {
        var restaurant = await CreateRestaurantAsync(open: false);
        var dish = await AddDishAsync(restaurant.Id);
        var customer = await RegisterCustomerAsync();

        var response = await PlaceOrderAsync(customer.Id, restaurant.Id, (dish.Id, 1));

        await AssertStatusAsync(response, HttpStatusCode.UnprocessableEntity);
        Assert.Contains("closed", (await ReadJsonAsync(response)).GetProperty("detail").GetString(), StringComparison.Ordinal);
        var history = await ReadAsync<PagedResult<OrderSummaryResponse>>(await Client.GetAsync($"/api/customers/{customer.Id}/orders"));
        Assert.Equal(0, history.TotalCount);
    }

    [Fact]
    public async Task US10_Problem_dishes_return_422_naming_every_one()
    {
        var restaurant = await CreateRestaurantAsync();
        var good = await AddDishAsync(restaurant.Id, name: "Good");
        var offSale = await AddDishAsync(restaurant.Id, name: "Off sale", available: false);
        var otherRestaurantDish = await AddDishAsync((await CreateRestaurantAsync()).Id, name: "Elsewhere");
        var unknown = Guid.NewGuid();
        var customer = await RegisterCustomerAsync();

        var response = await PlaceOrderAsync(customer.Id, restaurant.Id, (good.Id, 1), (offSale.Id, 1), (otherRestaurantDish.Id, 1), (unknown, 1));

        await AssertStatusAsync(response, HttpStatusCode.UnprocessableEntity);
        var problems = (await ReadJsonAsync(response)).GetProperty("problemDishes").EnumerateArray()
            .Select(p => (p.GetProperty("dishId").GetGuid(), p.GetProperty("reason").GetString()))
            .ToList();
        Assert.Equal([(offSale.Id, "Unavailable"), (otherRestaurantDish.Id, "NotOnMenu"), (unknown, "NotOnMenu")], problems);
    }

    [Fact]
    public async Task US10_Unknown_customer_or_restaurant_returns_404()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await AddDishAsync(restaurant.Id);
        var customer = await RegisterCustomerAsync();

        await AssertStatusAsync(await PlaceOrderAsync(Guid.NewGuid(), restaurant.Id, (dish.Id, 1)), HttpStatusCode.NotFound);
        await AssertStatusAsync(await PlaceOrderAsync(customer.Id, Guid.NewGuid(), (dish.Id, 1)), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task US10_Invalid_order_contents_return_400()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await AddDishAsync(restaurant.Id);
        var customer = await RegisterCustomerAsync();
        var many = Enumerable.Range(0, 21).Select(_ => (Guid.NewGuid(), 1)).ToArray();

        await AssertStatusAsync(await PlaceOrderAsync(customer.Id, restaurant.Id), HttpStatusCode.BadRequest);                         // no dishes
        await AssertStatusAsync(await PlaceOrderAsync(customer.Id, restaurant.Id, many), HttpStatusCode.BadRequest);                   // 21 dishes
        await AssertStatusAsync(await PlaceOrderAsync(customer.Id, restaurant.Id, (dish.Id, 0)), HttpStatusCode.BadRequest);           // quantity 0
        await AssertStatusAsync(await PlaceOrderAsync(customer.Id, restaurant.Id, (dish.Id, 11)), HttpStatusCode.BadRequest);          // quantity 11
        await AssertStatusAsync(await PlaceOrderAsync(customer.Id, restaurant.Id, (dish.Id, 1), (dish.Id, 2)), HttpStatusCode.BadRequest); // same dish twice
    }

    [Fact]
    public async Task US11_View_order_returns_everything_in_one_sql_query()
    {
        var order = await PlaceSimpleOrderAsync(price: 120m, quantity: 2);

        Factory.Commands.Reset();
        var response = await Client.GetAsync($"/api/orders/{order.Id}");
        var commands = Factory.Commands.Count;

        await AssertStatusAsync(response, HttpStatusCode.OK);
        Assert.Equal(1, commands);
        var details = await ReadAsync<OrderDetailsResponse>(response);
        Assert.Equal(order, details with { Lines = order.Lines }); // times included: the write returns exactly what is stored
        Assert.Equal(order.Lines, details.Lines);
    }

    [Fact]
    public async Task US11_Unknown_order_returns_404() =>
        await AssertStatusAsync(await Client.GetAsync($"/api/orders/{Guid.NewGuid()}"), HttpStatusCode.NotFound);

    [Fact]
    public async Task US12_History_is_newest_first_filterable_and_summarised()
    {
        var restaurant = await CreateRestaurantAsync(name: "History Place");
        var dal = await AddDishAsync(restaurant.Id, 100m, "Dal");
        var naan = await AddDishAsync(restaurant.Id, 30m, "Naan");
        var customer = await RegisterCustomerAsync();
        var first = await ReadAsync<OrderDetailsResponse>(await PlaceOrderAsync(customer.Id, restaurant.Id, (dal.Id, 1)));
        var second = await ReadAsync<OrderDetailsResponse>(await PlaceOrderAsync(customer.Id, restaurant.Id, (dal.Id, 2), (naan.Id, 3)));
        await AssertStatusAsync(await CancelAsync(first.Id), HttpStatusCode.OK);

        var history = await ReadAsync<PagedResult<OrderSummaryResponse>>(await Client.GetAsync($"/api/customers/{customer.Id}/orders"));
        Assert.Equal([second.Id, first.Id], history.Items.Select(o => o.Id));
        var latest = history.Items[0];
        Assert.Equal(("History Place", 2, 5, 330m, OrderStatus.Placed), (latest.RestaurantName, latest.DishCount, latest.ItemCount, latest.Total, latest.Status));

        var cancelled = await ReadAsync<PagedResult<OrderSummaryResponse>>(await Client.GetAsync($"/api/customers/{customer.Id}/orders?status=cancelled"));
        Assert.Equal([first.Id], cancelled.Items.Select(o => o.Id));
    }

    [Fact]
    public async Task US12_Unknown_customer_404_no_orders_empty_bad_status_400()
    {
        var customer = await RegisterCustomerAsync();

        await AssertStatusAsync(await Client.GetAsync($"/api/customers/{Guid.NewGuid()}/orders"), HttpStatusCode.NotFound);
        var empty = await ReadAsync<PagedResult<OrderSummaryResponse>>(await Client.GetAsync($"/api/customers/{customer.Id}/orders"));
        Assert.Equal((0, 0), (empty.TotalCount, empty.Items.Count));
        await AssertStatusAsync(await Client.GetAsync($"/api/customers/{customer.Id}/orders?status=Lost"), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task US13_Order_moves_forward_one_step_at_a_time_then_is_final()
    {
        var order = await PlaceSimpleOrderAsync();
        var url = $"/api/orders/{order.Id}/status";
        var previousChange = order.StatusChangedAt;

        foreach (var status in new[] { "Preparing", "OutForDelivery", "Delivered" })
        {
            var response = await PatchAsync(url, new { status });
            await AssertStatusAsync(response, HttpStatusCode.OK);
            var changed = await ReadAsync<OrderStatusResponse>(response);
            Assert.Equal(status, changed.Status.ToString());
            Assert.True(changed.StatusChangedAt > previousChange);
            previousChange = changed.StatusChangedAt;
        }

        var afterFinal = await PatchAsync(url, new { status = "Preparing" });
        await AssertStatusAsync(afterFinal, HttpStatusCode.Conflict);
        Assert.Contains("can no longer change", (await ReadJsonAsync(afterFinal)).GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Delivered")]      // skips steps
    [InlineData("OutForDelivery")] // skips a step
    [InlineData("Placed")]         // no change
    [InlineData("Cancelled")]      // cancelling is the customer's action
    public async Task US13_Invalid_transition_from_Placed_returns_409(string status)
    {
        var order = await PlaceSimpleOrderAsync();
        await AssertStatusAsync(await PatchAsync($"/api/orders/{order.Id}/status", new { status }), HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task US13_Going_backwards_returns_409_unknown_order_404_bad_status_400()
    {
        var order = await PlaceSimpleOrderAsync();
        var url = $"/api/orders/{order.Id}/status";
        await AssertStatusAsync(await PatchAsync(url, new { status = "Preparing" }), HttpStatusCode.OK);

        await AssertStatusAsync(await PatchAsync(url, new { status = "Placed" }), HttpStatusCode.Conflict);
        await AssertStatusAsync(await PatchAsync($"/api/orders/{Guid.NewGuid()}/status", new { status = "Preparing" }), HttpStatusCode.NotFound);
        await AssertStatusAsync(await PatchAsync(url, new { status = "Lost" }), HttpStatusCode.BadRequest);
        await AssertStatusAsync(await PatchAsync(url, new { }), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task US14_Placed_order_can_be_cancelled_once()
    {
        var order = await PlaceSimpleOrderAsync();

        var response = await CancelAsync(order.Id);

        await AssertStatusAsync(response, HttpStatusCode.OK);
        Assert.Equal(OrderStatus.Cancelled, (await ReadAsync<OrderStatusResponse>(response)).Status);
        await AssertStatusAsync(await CancelAsync(order.Id), HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task US14_Late_cancellation_returns_409_saying_why_and_unknown_order_404()
    {
        var order = await PlaceSimpleOrderAsync();
        await AssertStatusAsync(await PatchAsync($"/api/orders/{order.Id}/status", new { status = "Preparing" }), HttpStatusCode.OK);

        var response = await CancelAsync(order.Id);

        await AssertStatusAsync(response, HttpStatusCode.Conflict);
        Assert.Contains("only be cancelled while it is Placed", (await ReadJsonAsync(response)).GetProperty("detail").GetString(), StringComparison.Ordinal);
        await AssertStatusAsync(await CancelAsync(Guid.NewGuid()), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task US16_Cancelling_without_a_valid_reason_returns_400_and_changes_nothing()
    {
        var order = await PlaceSimpleOrderAsync();
        var url = $"/api/orders/{order.Id}/cancel";

        await AssertStatusAsync(await Client.PostAsync(url, null), HttpStatusCode.BadRequest);                          // no body
        await AssertStatusAsync(await PostAsync(url, new { }), HttpStatusCode.BadRequest);                              // no reason
        await AssertStatusAsync(await PostAsync(url, new { reason = "   " }), HttpStatusCode.BadRequest);               // blank
        await AssertStatusAsync(await PostAsync(url, new { reason = new string('r', 251) }), HttpStatusCode.BadRequest); // too long

        var unchanged = await ReadAsync<OrderDetailsResponse>(await Client.GetAsync($"/api/orders/{order.Id}"));
        Assert.Equal(OrderStatus.Placed, unchanged.Status);
    }

    [Fact]
    public async Task US16_Order_details_show_the_reason_and_time_of_cancellation()
    {
        var order = await PlaceSimpleOrderAsync();
        var reason = new string('r', 250);

        var cancelled = await ReadAsync<OrderStatusResponse>(await CancelAsync(order.Id, reason));
        var details = await ReadAsync<OrderDetailsResponse>(await Client.GetAsync($"/api/orders/{order.Id}"));

        Assert.Equal(OrderStatus.Cancelled, details.Status);
        Assert.Equal(reason, details.CancellationReason);
        Assert.Equal(cancelled.StatusChangedAt, details.CancelledAt);
    }

    [Fact]
    public async Task US16_Orders_that_are_not_cancelled_show_no_reason_or_time()
    {
        var order = await PlaceSimpleOrderAsync();
        await AssertStatusAsync(await PatchAsync($"/api/orders/{order.Id}/status", new { status = "Preparing" }), HttpStatusCode.OK);

        var details = await ReadAsync<OrderDetailsResponse>(await Client.GetAsync($"/api/orders/{order.Id}"));

        Assert.Null(details.CancellationReason);
        Assert.Null(details.CancelledAt);
    }
}
