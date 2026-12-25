using System.Net;
using QuickBite.Application.Common;
using QuickBite.Application.Dishes;
using QuickBite.Domain.Dishes;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

public sealed class DishesTests(QuickBiteApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task US05_Add_dish_returns_201_available_and_fetchable_at_location()
    {
        var restaurant = await CreateRestaurantAsync(open: false); // a closed restaurant can still build its menu

        var response = await PostAsync($"/api/restaurants/{restaurant.Id}/dishes",
            new { name = "Gulab Jamun", description = "Two pieces", price = 90.50m, category = "dessert" });

        await AssertStatusAsync(response, HttpStatusCode.Created);
        var dish = await ReadAsync<DishResponse>(response);
        Assert.Equal(("Gulab Jamun", "Two pieces", 90.50m, DishCategory.Dessert, true),
            (dish.Name, dish.Description, dish.Price, dish.Category, dish.IsAvailable));
        Assert.Equal(dish.Id, (await ReadAsync<DishResponse>(await Client.GetAsync(response.Headers.Location))).Id);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10000.01)]
    [InlineData(99.999)]
    public async Task US05_Invalid_price_returns_400(decimal price)
    {
        var restaurant = await CreateRestaurantAsync();
        await AssertStatusAsync(
            await PostAsync($"/api/restaurants/{restaurant.Id}/dishes", new { name = "Dal", price, category = "MainCourse" }),
            HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(10000)]
    public async Task US05_Boundary_prices_are_accepted(decimal price)
    {
        var restaurant = await CreateRestaurantAsync();
        await AssertStatusAsync(
            await PostAsync($"/api/restaurants/{restaurant.Id}/dishes", new { name = "Dal", price, category = "MainCourse" }),
            HttpStatusCode.Created);
    }

    [Fact]
    public async Task US05_Invalid_name_description_or_category_returns_400()
    {
        var url = $"/api/restaurants/{(await CreateRestaurantAsync()).Id}/dishes";

        await AssertStatusAsync(await PostAsync(url, new { name = new string('n', 101), price = 10, category = "Starter" }), HttpStatusCode.BadRequest);
        await AssertStatusAsync(await PostAsync(url, new { name = "Dal", description = new string('d', 501), price = 10, category = "Starter" }), HttpStatusCode.BadRequest);
        await AssertStatusAsync(await PostAsync(url, new { name = "Dal", price = 10 }), HttpStatusCode.BadRequest);
        await AssertStatusAsync(await PostAsync(url, new { name = "Dal", price = 10, category = "Snack" }), HttpStatusCode.BadRequest);
        await AssertStatusAsync(await PostAsync(url, new { name = "Dal", price = 10, category = 1 }), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task US05_Unknown_restaurant_returns_404() =>
        await AssertStatusAsync(
            await PostAsync($"/api/restaurants/{Guid.NewGuid()}/dishes", new { name = "Dal", price = 10, category = "Starter" }),
            HttpStatusCode.NotFound);

    [Fact]
    public async Task US06_Edit_dish_updates_all_fields_but_keeps_availability()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await AddDishAsync(restaurant.Id, available: false);

        var response = await PutAsync($"/api/restaurants/{restaurant.Id}/dishes/{dish.Id}",
            new { name = "Royal Dal", description = "Slow cooked", price = 199.99m, category = "Starter" });

        await AssertStatusAsync(response, HttpStatusCode.OK);
        var edited = await ReadAsync<DishResponse>(response);
        Assert.Equal(("Royal Dal", "Slow cooked", 199.99m, DishCategory.Starter, false),
            (edited.Name, edited.Description, edited.Price, edited.Category, edited.IsAvailable));
    }

    [Fact]
    public async Task US06_Edit_applies_the_same_rules_and_404s()
    {
        var restaurant = await CreateRestaurantAsync();
        var other = await CreateRestaurantAsync();
        var dish = await AddDishAsync(restaurant.Id);
        var body = new { name = "Dal", price = 10, category = "Starter" };

        await AssertStatusAsync(await PutAsync($"/api/restaurants/{restaurant.Id}/dishes/{dish.Id}", new { name = "Dal", price = 0, category = "Starter" }), HttpStatusCode.BadRequest);
        await AssertStatusAsync(await PutAsync($"/api/restaurants/{restaurant.Id}/dishes/{Guid.NewGuid()}", body), HttpStatusCode.NotFound);
        await AssertStatusAsync(await PutAsync($"/api/restaurants/{other.Id}/dishes/{dish.Id}", body), HttpStatusCode.NotFound); // another restaurant's dish
        await AssertStatusAsync(await PutAsync($"/api/restaurants/{Guid.NewGuid()}/dishes/{dish.Id}", body), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task US07_Dish_can_be_taken_off_sale_and_back_and_is_never_deleted()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await AddDishAsync(restaurant.Id);
        var url = $"/api/restaurants/{restaurant.Id}/dishes/{dish.Id}";

        await AssertStatusAsync(await PatchAsync($"{url}/availability", new { isAvailable = false }), HttpStatusCode.NoContent);
        Assert.False((await ReadAsync<DishResponse>(await Client.GetAsync(url))).IsAvailable);

        await AssertStatusAsync(await PatchAsync($"{url}/availability", new { isAvailable = true }), HttpStatusCode.NoContent);
        Assert.True((await ReadAsync<DishResponse>(await Client.GetAsync(url))).IsAvailable);

        await AssertStatusAsync(await Client.DeleteAsync(url), HttpStatusCode.MethodNotAllowed);
        await AssertStatusAsync(await PatchAsync($"{url}/availability", new { }), HttpStatusCode.BadRequest);
        await AssertStatusAsync(await PatchAsync($"/api/restaurants/{restaurant.Id}/dishes/{Guid.NewGuid()}/availability", new { isAvailable = true }), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task US08_Menu_filters_sorts_and_pages()
    {
        var restaurant = await CreateRestaurantAsync();
        await AddDishAsync(restaurant.Id, 100m, "Samosa", "Starter");
        await AddDishAsync(restaurant.Id, 300m, "Biryani", "MainCourse");
        await AddDishAsync(restaurant.Id, 500m, "Thali", "MainCourse", available: false);
        await AddDishAsync(restaurant.Id, 200m, "Kulfi", "Dessert");
        var url = $"/api/restaurants/{restaurant.Id}/dishes";

        async Task<PagedResult<DishSummary>> Menu(string query) => await ReadAsync<PagedResult<DishSummary>>(await Client.GetAsync($"{url}?{query}"));

        Assert.Equal(["Biryani", "Thali"], (await Menu("category=mainCourse")).Items.Select(d => d.Name));
        Assert.Equal(["Kulfi", "Samosa"], (await Menu("maxPrice=200")).Items.Select(d => d.Name));
        Assert.Equal(3, (await Menu("availableOnly=true")).TotalCount);
        Assert.Equal(4, (await Menu("")).TotalCount); // default shows the whole menu, including off-sale dishes

        var byPrice = await Menu("sortBy=price&sortDirection=desc&pageSize=3");
        Assert.Equal([500m, 300m, 200m], byPrice.Items.Select(d => d.Price));
        Assert.Equal((4, 2), (byPrice.TotalCount, byPrice.TotalPages));
    }

    [Theory]
    [InlineData("sortBy=category")]
    [InlineData("category=Snack")]
    [InlineData("category=1")]
    [InlineData("maxPrice=0")]
    public async Task US08_Bad_menu_query_returns_400(string query)
    {
        var restaurant = await CreateRestaurantAsync();
        await AssertStatusAsync(await Client.GetAsync($"/api/restaurants/{restaurant.Id}/dishes?{query}"), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task US08_Menu_of_unknown_restaurant_returns_404() =>
        await AssertStatusAsync(await Client.GetAsync($"/api/restaurants/{Guid.NewGuid()}/dishes"), HttpStatusCode.NotFound);

    [Fact]
    public async Task US15_Dish_can_be_added_as_vegetarian_and_the_menu_shows_and_filters_it()
    {
        var restaurant = await CreateRestaurantAsync();
        var url = $"/api/restaurants/{restaurant.Id}/dishes";
        var paneer = await ReadAsync<DishResponse>(await PostAsync(url, new { name = "Paneer Tikka", price = 240, category = "Starter", isVegetarian = true }));
        var chicken = await ReadAsync<DishResponse>(await PostAsync(url, new { name = "Chicken Tikka", price = 280, category = "Starter" }));

        Assert.True(paneer.IsVegetarian);
        Assert.False(chicken.IsVegetarian); // omitted on add means not vegetarian

        var vegetarian = await ReadAsync<PagedResult<DishSummary>>(await Client.GetAsync($"{url}?vegetarianOnly=true"));
        Assert.Equal(["Paneer Tikka"], vegetarian.Items.Select(d => d.Name));
        Assert.True(vegetarian.Items[0].IsVegetarian);

        var menu = await ReadAsync<PagedResult<DishSummary>>(await Client.GetAsync(url));
        Assert.Equal([false, true], menu.Items.Select(d => d.IsVegetarian)); // Chicken, Paneer (by name)
    }

    [Fact]
    public async Task US15_Editing_without_the_flag_keeps_it_and_editing_with_it_changes_it()
    {
        var restaurant = await CreateRestaurantAsync();
        var url = $"/api/restaurants/{restaurant.Id}/dishes";
        var dish = await ReadAsync<DishResponse>(await PostAsync(url, new { name = "Dal", price = 120, category = "MainCourse", isVegetarian = true }));

        var keptByOldClient = await ReadAsync<DishResponse>(await PutAsync($"{url}/{dish.Id}", new { name = "Dal Tadka", price = 130, category = "MainCourse" }));
        Assert.True(keptByOldClient.IsVegetarian);

        var changed = await ReadAsync<DishResponse>(await PutAsync($"{url}/{dish.Id}", new { name = "Dal Gosht", price = 260, category = "MainCourse", isVegetarian = false }));
        Assert.False(changed.IsVegetarian);
    }

    [Fact]
    public async Task US15_Non_boolean_vegetarian_filter_returns_400()
    {
        var restaurant = await CreateRestaurantAsync();
        await AssertStatusAsync(await Client.GetAsync($"/api/restaurants/{restaurant.Id}/dishes?vegetarianOnly=maybe"), HttpStatusCode.BadRequest);
    }
}
