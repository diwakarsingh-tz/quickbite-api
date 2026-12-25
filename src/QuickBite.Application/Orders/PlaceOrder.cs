using FluentValidation;
using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>US-10 · Place an order.</summary>
public sealed record PlaceOrderRequest(Guid CustomerId, Guid RestaurantId, IReadOnlyList<PlaceOrderItem>? Items);

public sealed record PlaceOrderItem(Guid DishId, int Quantity);

/// <summary>Checks that need only the request itself (400) - they run before any database access.</summary>
public sealed class PlaceOrderValidator : AbstractValidator<PlaceOrderRequest>
{
    public PlaceOrderValidator()
    {
        RuleFor(r => r.CustomerId).NotEmpty();
        RuleFor(r => r.RestaurantId).NotEmpty();

        RuleFor(r => r.Items)
            .NotEmpty().WithMessage("An order must contain at least one dish.")
            .Must(items => items is null || items.Count <= Order.MaxDistinctDishes)
            .WithMessage($"An order can contain at most {Order.MaxDistinctDishes} different dishes.")
            .Must(items => items is null || items.Where(i => i is not null).Select(i => i.DishId).Distinct().Count() == items.Count(i => i is not null))
            .WithMessage("The same dish cannot appear twice in one order; increase its quantity instead.");

        RuleForEach(r => r.Items)
            .NotNull()
            .ChildRules(item =>
            {
                item.RuleFor(i => i.DishId).NotEmpty();
                item.RuleFor(i => i.Quantity).InclusiveBetween(Order.MinQuantity, Order.MaxQuantity);
            });
    }
}

public sealed class PlaceOrderHandler(
    ICustomerRepository customers,
    IRestaurantRepository restaurants,
    IDishRepository dishes,
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    DeliveryFeePolicy deliveryFeePolicy,
    TimeProvider clock,
    ILogger<PlaceOrderHandler> logger)
{
    public async Task<OrderDetailsResponse> HandleAsync(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        // 404s (US-10 AC4)
        var customer = await customers.GetByIdAsync(request.CustomerId, cancellationToken)
                       ?? throw new NotFoundException("Customer", request.CustomerId);
        var restaurant = await restaurants.GetByIdAsync(request.RestaurantId, cancellationToken)
                         ?? throw new NotFoundException("Restaurant", request.RestaurantId);

        var items = request.Items!.Select(i => new OrderItem(i.DishId, i.Quantity)).ToList();
        var requestedDishes = await dishes.GetByIdsAsync(items.ConvertAll(i => i.DishId), cancellationToken); // one query

        // 422s, snapshot and pricing live in the aggregate. A rejected order throws here and is never saved.
        var order = Order.Place(customer, restaurant, items, requestedDishes, deliveryFeePolicy, clock.GetUtcNow());

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        OrderLog.OrderPlaced(logger, order.Id, customer.Id, restaurant.Id, order.Lines.Count, order.Total);
        return OrderDetailsResponse.From(order, restaurant, customer);
    }
}
