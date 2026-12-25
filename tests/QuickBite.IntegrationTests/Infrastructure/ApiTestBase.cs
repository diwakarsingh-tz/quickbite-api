using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;

namespace QuickBite.IntegrationTests.Infrastructure;

[Collection(nameof(ApiCollection))]
public abstract class ApiTestBase(QuickBiteApiFactory factory)
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    protected QuickBiteApiFactory Factory { get; } = factory;

    protected HttpClient Client { get; } = factory.CreateClient();

    /// <summary>A city name unique to the calling test, so list assertions see only that test's data.</summary>
    protected static string UniqueCity() => "City-" + Guid.NewGuid().ToString("N")[..12];

    protected static string UniqueEmail() => $"user.{Guid.NewGuid():N}@example.com";

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Json);

    protected static async Task AssertStatusAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        if (response.StatusCode != expected)
        {
            Assert.Fail($"Expected {(int)expected} but got {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        }
    }

    protected Task<HttpResponseMessage> PostAsync(string url, object body) => Client.PostAsJsonAsync(url, body, Json);

    protected Task<HttpResponseMessage> PutAsync(string url, object body) => Client.PutAsJsonAsync(url, body, Json);

    protected Task<HttpResponseMessage> PatchAsync(string url, object body) => Client.PatchAsJsonAsync(url, body, Json);

    protected async Task<RestaurantResponse> CreateRestaurantAsync(string? city = null, bool open = true, string name = "Test Kitchen")
    {
        var response = await PostAsync("/api/restaurants", new { name, city = city ?? UniqueCity() });
        await AssertStatusAsync(response, HttpStatusCode.Created);
        var restaurant = await ReadAsync<RestaurantResponse>(response);
        if (open)
        {
            await AssertStatusAsync(await PatchAsync($"/api/restaurants/{restaurant.Id}/status", new { isOpen = true }), HttpStatusCode.NoContent);
        }

        return restaurant;
    }

    protected async Task<DishResponse> AddDishAsync(
        Guid restaurantId, decimal price = 100m, string name = "Dal Makhani", string category = "MainCourse", bool available = true)
    {
        var response = await PostAsync($"/api/restaurants/{restaurantId}/dishes", new { name, price, category });
        await AssertStatusAsync(response, HttpStatusCode.Created);
        var dish = await ReadAsync<DishResponse>(response);
        if (!available)
        {
            await AssertStatusAsync(
                await PatchAsync($"/api/restaurants/{restaurantId}/dishes/{dish.Id}/availability", new { isAvailable = false }),
                HttpStatusCode.NoContent);
        }

        return dish;
    }

    protected async Task<CustomerResponse> RegisterCustomerAsync()
    {
        var response = await PostAsync("/api/customers", new { fullName = "Asha Rao", email = UniqueEmail(), phoneNumber = "9876543210" });
        await AssertStatusAsync(response, HttpStatusCode.Created);
        return await ReadAsync<CustomerResponse>(response);
    }

    protected Task<HttpResponseMessage> PlaceOrderAsync(Guid customerId, Guid restaurantId, params (Guid DishId, int Quantity)[] items) =>
        PostAsync("/api/orders", new
        {
            customerId,
            restaurantId,
            items = items.Select(i => new { dishId = i.DishId, quantity = i.Quantity }),
        });

    protected Task<HttpResponseMessage> CancelAsync(Guid orderId, string reason = "Ordered by mistake") =>
        PostAsync($"/api/orders/{orderId}/cancel", new { reason });

    /// <summary>An open restaurant, one dish and a customer, with an order placed for that dish.</summary>
    protected async Task<OrderDetailsResponse> PlaceSimpleOrderAsync(decimal price = 100m, int quantity = 1)
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await AddDishAsync(restaurant.Id, price);
        var customer = await RegisterCustomerAsync();
        var response = await PlaceOrderAsync(customer.Id, restaurant.Id, (dish.Id, quantity));
        await AssertStatusAsync(response, HttpStatusCode.Created);
        return await ReadAsync<OrderDetailsResponse>(response);
    }
}
