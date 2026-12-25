using QuickBite.Domain.Customers;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;
using QuickBite.Application.Common;

namespace QuickBite.Application.Orders;

public sealed record OrderLineResponse(Guid DishId, string DishName, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record OrderRestaurantResponse(Guid Id, string Name);

public sealed record OrderCustomerResponse(Guid Id, string FullName);

/// <summary>US-11 AC1: everything about one order. US-16 AC3: cancellation reason and time (null unless cancelled since Sprint 2).</summary>
public sealed record OrderDetailsResponse(
    Guid Id,
    OrderStatus Status,
    OrderRestaurantResponse Restaurant,
    OrderCustomerResponse Customer,
    DateTimeOffset PlacedAt,
    DateTimeOffset StatusChangedAt,
    IReadOnlyList<OrderLineResponse> Lines,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Total,
    string? CancellationReason,
    DateTimeOffset? CancelledAt)
{
    public static OrderDetailsResponse From(Order order, Restaurant restaurant, Customer customer) =>
        new(order.Id,
            order.Status,
            new OrderRestaurantResponse(restaurant.Id, restaurant.Name),
            new OrderCustomerResponse(customer.Id, customer.FullName),
            order.PlacedAt,
            order.StatusChangedAt,
            order.Lines
                .OrderBy(l => l.DishName).ThenBy(l => l.Id)
                .Select(l => new OrderLineResponse(l.DishId, l.DishName, l.UnitPrice, l.Quantity, l.LineTotal))
                .ToList(),
            order.Subtotal,
            order.DeliveryFee,
            order.Total,
            order.CancellationReason,
            order.CancelledAt);
}

/// <summary>US-12 AC3: one history entry - no line list. DishCount = different dishes, ItemCount = total portions.</summary>
public sealed record OrderSummaryResponse(
    Guid Id, string RestaurantName, int DishCount, int ItemCount, decimal Total, OrderStatus Status, DateTimeOffset PlacedAt);

public sealed record OrderStatusResponse(Guid Id, OrderStatus Status, DateTimeOffset StatusChangedAt)
{
    public static OrderStatusResponse From(Order order) => new(order.Id, order.Status, order.StatusChangedAt);
}

public sealed record OrderHistoryCriteria(Guid CustomerId, OrderStatus? Status, int Page, int PageSize);

/// <summary>Write-side port for the Order aggregate.</summary>
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    void Add(Order order);
}

/// <summary>Read-side port for orders.</summary>
public interface IOrderReadService
{
    /// <summary>The whole order in one SQL query (US-11 AC3).</summary>
    Task<OrderDetailsResponse?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<OrderSummaryResponse>> ListForCustomerAsync(OrderHistoryCriteria criteria, CancellationToken cancellationToken);
}
