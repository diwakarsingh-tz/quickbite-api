using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Application;

/// <summary>The application layer is testable without a database: its ports are replaced by in-memory fakes.</summary>
public sealed class PlaceOrderHandlerTests
{
    private readonly Fakes _fakes = new();

    [Fact]
    public async Task US10_Unknown_customer_is_not_found_and_nothing_is_saved()
    {
        var restaurant = TestData.OpenRestaurant();
        _fakes.Restaurants.Add(restaurant);

        var request = new PlaceOrderRequest(Guid.NewGuid(), restaurant.Id, [new PlaceOrderItem(Guid.NewGuid(), 1)]);

        await Assert.ThrowsAsync<NotFoundException>(() => _fakes.Handler().HandleAsync(request, CancellationToken.None));
        Assert.Empty(_fakes.Orders.Added);
        Assert.Equal(0, _fakes.UnitOfWork.Saves);
    }

    [Fact]
    public async Task US10_Valid_order_is_priced_saved_once_and_timestamped_by_the_clock()
    {
        var customer = TestData.Customer();
        var restaurant = TestData.OpenRestaurant();
        var dish = TestData.Dish(restaurant, 320m);
        _fakes.Customers.Add(customer);
        _fakes.Restaurants.Add(restaurant);
        _fakes.Dishes.Add(dish);

        var response = await _fakes.Handler().HandleAsync(
            new PlaceOrderRequest(customer.Id, restaurant.Id, [new PlaceOrderItem(dish.Id, 1)]), CancellationToken.None);

        Assert.Equal((320m, 40m, 360m), (response.Subtotal, response.DeliveryFee, response.Total));
        Assert.Equal(_fakes.Clock.GetUtcNow(), response.PlacedAt);
        Assert.Single(_fakes.Orders.Added);
        Assert.Equal(1, _fakes.UnitOfWork.Saves);
    }

    private sealed class Fakes
    {
        public FakeCustomers Customers { get; } = new();
        public FakeRestaurants Restaurants { get; } = new();
        public FakeDishes Dishes { get; } = new();
        public FakeOrders Orders { get; } = new();
        public FakeUnitOfWork UnitOfWork { get; } = new();
        public FakeTimeProvider Clock { get; } = new(TestData.Now);

        public PlaceOrderHandler Handler() => new(
            Customers, Restaurants, Dishes, Orders, UnitOfWork, TestData.DefaultFee, Clock, NullLogger<PlaceOrderHandler>.Instance);
    }

    private sealed class FakeCustomers : List<Customer>, ICustomerRepository
    {
        public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Find(c => c.Id == id));
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Exists(c => c.Id == id));
        public Task<bool> IsEmailTakenAsync(Email email, CancellationToken cancellationToken) => Task.FromResult(Exists(c => c.Email == email));
        void ICustomerRepository.Add(Customer customer) => Add(customer);
    }

    private sealed class FakeRestaurants : List<Restaurant>, IRestaurantRepository
    {
        public Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Find(r => r.Id == id));
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Exists(r => r.Id == id));
        void IRestaurantRepository.Add(Restaurant restaurant) => Add(restaurant);
    }

    private sealed class FakeDishes : List<Dish>, IDishRepository
    {
        public Task<Dish?> GetAsync(Guid restaurantId, Guid dishId, CancellationToken cancellationToken) =>
            Task.FromResult(Find(d => d.Id == dishId && d.RestaurantId == restaurantId));
        public Task<IReadOnlyList<Dish>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Dish>>(FindAll(d => ids.Contains(d.Id)));
        void IDishRepository.Add(Dish dish) => Add(dish);
    }

    private sealed class FakeOrders : IOrderRepository
    {
        public List<Order> Added { get; } = [];
        public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Added.Find(o => o.Id == id));
        public void Add(Order order) => Added.Add(order);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Saves { get; private set; }
        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            Saves++;
            return Task.CompletedTask;
        }
    }
}
