using System.Net;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

public sealed class RestaurantsTests(QuickBiteApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task US01_Onboard_returns_201_with_location_and_a_closed_restaurant()
    {
        var before = DateTimeOffset.UtcNow.AddSeconds(-5);

        var response = await PostAsync("/api/restaurants", new { name = "  Spice Route ", city = "Bengaluru" });

        await AssertStatusAsync(response, HttpStatusCode.Created);
        var created = await ReadAsync<RestaurantResponse>(response);
        Assert.Equal(("Spice Route", "Bengaluru", false), (created.Name, created.City, created.IsOpen));
        Assert.True(created.JoinedAt >= before);
        Assert.Equal($"/api/restaurants/{created.Id}", response.Headers.Location!.AbsolutePath);

        var fetched = await ReadAsync<RestaurantDetailsResponse>(await Client.GetAsync(response.Headers.Location));
        Assert.Equal(created.Id, fetched.Id);
    }

    [Theory]
    [InlineData(null, "Pune")]
    [InlineData("   ", "Pune")]
    [InlineData("Name", null)]
    [InlineData("Name", "")]
    public async Task US01_Missing_name_or_city_returns_400(string? name, string? city) =>
        await AssertStatusAsync(await PostAsync("/api/restaurants", new { name, city }), HttpStatusCode.BadRequest);

    [Fact]
    public async Task US01_Name_over_100_characters_returns_400_and_100_is_accepted()
    {
        await AssertStatusAsync(await PostAsync("/api/restaurants", new { name = new string('n', 101), city = "Pune" }), HttpStatusCode.BadRequest);
        await AssertStatusAsync(await PostAsync("/api/restaurants", new { name = new string('n', 100), city = "Pune" }), HttpStatusCode.Created);
    }

    [Fact]
    public async Task US01_City_has_no_length_limit() =>
        await AssertStatusAsync(await PostAsync("/api/restaurants", new { name = "Long City", city = new string('c', 300) }), HttpStatusCode.Created);

    [Fact]
    public async Task US02_Browse_filters_by_city_case_insensitively_and_by_open_sorts_and_pages()
    {
        var city = UniqueCity();
        await CreateRestaurantAsync(city, open: true, name: "Alpha");
        await CreateRestaurantAsync(city, open: false, name: "Charlie");
        await CreateRestaurantAsync(city, open: true, name: "Bravo");

        var all = await ReadAsync<PagedResult<RestaurantResponse>>(
            await Client.GetAsync($"/api/restaurants?city={city.ToUpperInvariant()}&sortBy=name&sortDirection=desc&pageSize=2"));
        Assert.Equal((3, 2), (all.TotalCount, all.TotalPages));
        Assert.Equal(["Charlie", "Bravo"], all.Items.Select(r => r.Name));

        var page2 = await ReadAsync<PagedResult<RestaurantResponse>>(
            await Client.GetAsync($"/api/restaurants?city={city}&sortBy=name&sortDirection=desc&pageSize=2&page=2"));
        Assert.Equal(["Alpha"], page2.Items.Select(r => r.Name));

        var open = await ReadAsync<PagedResult<RestaurantResponse>>(await Client.GetAsync($"/api/restaurants?city={city}&isOpen=true"));
        Assert.Equal(["Alpha", "Bravo"], open.Items.Select(r => r.Name));

        var newestFirst = await ReadAsync<PagedResult<RestaurantResponse>>(
            await Client.GetAsync($"/api/restaurants?city={city}&sortBy=joinedAt&sortDirection=desc"));
        Assert.Equal(["Bravo", "Charlie", "Alpha"], newestFirst.Items.Select(r => r.Name));
    }

    [Fact]
    public async Task US02_Page_past_the_end_is_empty_with_real_totals()
    {
        var city = UniqueCity();
        await CreateRestaurantAsync(city);

        var result = await ReadAsync<PagedResult<RestaurantResponse>>(await Client.GetAsync($"/api/restaurants?city={city}&page=99"));

        Assert.Empty(result.Items);
        Assert.Equal((1, 1), (result.TotalCount, result.TotalPages));
    }

    [Theory]
    [InlineData("sortBy=city")]
    [InlineData("sortDirection=up")]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("isOpen=maybe")]
    public async Task US02_Unsupported_sort_or_bad_paging_returns_400(string query) =>
        await AssertStatusAsync(await Client.GetAsync($"/api/restaurants?{query}"), HttpStatusCode.BadRequest);

    [Fact]
    public async Task US03_View_shows_details_and_counts_only_available_dishes()
    {
        var restaurant = await CreateRestaurantAsync();
        await AddDishAsync(restaurant.Id, name: "Available");
        await AddDishAsync(restaurant.Id, name: "Off sale", available: false);

        var details = await ReadAsync<RestaurantDetailsResponse>(await Client.GetAsync($"/api/restaurants/{restaurant.Id}"));

        Assert.Equal((restaurant.Name, restaurant.City, true, 1), (details.Name, details.City, details.IsOpen, details.AvailableDishCount));
    }

    [Fact]
    public async Task US03_Unknown_restaurant_returns_404() =>
        await AssertStatusAsync(await Client.GetAsync($"/api/restaurants/{Guid.NewGuid()}"), HttpStatusCode.NotFound);

    [Fact]
    public async Task US04_Open_and_close_and_a_closed_restaurant_still_appears_in_browsing()
    {
        var city = UniqueCity();
        var restaurant = await CreateRestaurantAsync(city, open: true);

        await AssertStatusAsync(await PatchAsync($"/api/restaurants/{restaurant.Id}/status", new { isOpen = false }), HttpStatusCode.NoContent);

        var details = await ReadAsync<RestaurantDetailsResponse>(await Client.GetAsync($"/api/restaurants/{restaurant.Id}"));
        Assert.False(details.IsOpen);
        var browse = await ReadAsync<PagedResult<RestaurantResponse>>(await Client.GetAsync($"/api/restaurants?city={city}"));
        Assert.Single(browse.Items);
    }

    [Fact]
    public async Task US04_Unknown_restaurant_returns_404_and_missing_flag_returns_400()
    {
        await AssertStatusAsync(await PatchAsync($"/api/restaurants/{Guid.NewGuid()}/status", new { isOpen = true }), HttpStatusCode.NotFound);
        var restaurant = await CreateRestaurantAsync();
        await AssertStatusAsync(await PatchAsync($"/api/restaurants/{restaurant.Id}/status", new { }), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Malformed_id_returns_400() =>
        await AssertStatusAsync(await Client.GetAsync("/api/restaurants/not-a-guid"), HttpStatusCode.BadRequest);
}
