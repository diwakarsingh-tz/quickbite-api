using System.Net;
using QuickBite.Application.Customers;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

public sealed class CustomersTests(QuickBiteApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task US09_Sign_up_returns_201_with_location_and_joined_time()
    {
        var email = UniqueEmail();

        var response = await PostAsync("/api/customers", new { fullName = "Asha Rao", email = email.ToUpperInvariant(), phoneNumber = "9876543210" });

        await AssertStatusAsync(response, HttpStatusCode.Created);
        var customer = await ReadAsync<CustomerResponse>(response);
        Assert.Equal(("Asha Rao", email, "9876543210"), (customer.FullName, customer.Email, customer.PhoneNumber));
        Assert.True(customer.JoinedAt > DateTimeOffset.UtcNow.AddMinutes(-1));
        Assert.Equal(customer.Id, (await ReadAsync<CustomerResponse>(await Client.GetAsync(response.Headers.Location))).Id);
    }

    [Fact]
    public async Task US09_Same_email_in_any_letter_case_returns_409()
    {
        var email = UniqueEmail();
        await AssertStatusAsync(await PostAsync("/api/customers", new { fullName = "Asha", email, phoneNumber = "9876543210" }), HttpStatusCode.Created);

        var duplicate = await PostAsync("/api/customers", new { fullName = "Other", email = "  " + email.ToUpperInvariant(), phoneNumber = "9123456780" });

        await AssertStatusAsync(duplicate, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task US09_Simultaneous_duplicate_sign_ups_give_one_201_and_one_409_never_500()
    {
        var email = UniqueEmail();
        var attempts = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            PostAsync("/api/customers", new { fullName = "Asha", email, phoneNumber = "9876543210" })));

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.Conflict],
            attempts.Select(r => r.StatusCode).Order());
    }

    [Theory]
    [InlineData("", "a@example.com", "9876543210")]
    [InlineData("Asha", "not-an-email", "9876543210")]
    [InlineData("Asha", "Asha <a@example.com>", "9876543210")]
    [InlineData("Asha", "a b@example.com", "9876543210")]
    [InlineData("Asha", "a@example.com", "987654321")]
    [InlineData("Asha", "a@example.com", "98765432100")]
    [InlineData("Asha", "a@example.com", "+919876543")]
    [InlineData("Asha", null, "9876543210")]
    public async Task US09_Invalid_sign_up_returns_400(string? fullName, string? email, string? phoneNumber) =>
        await AssertStatusAsync(await PostAsync("/api/customers", new { fullName, email, phoneNumber }), HttpStatusCode.BadRequest);

    [Fact]
    public async Task Unknown_customer_returns_404() =>
        await AssertStatusAsync(await Client.GetAsync($"/api/customers/{Guid.NewGuid()}"), HttpStatusCode.NotFound);
}
