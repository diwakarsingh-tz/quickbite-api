using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Domain.Orders;

/// <summary>
/// A customer's order from one restaurant: a financial record. Aggregate root owning its lines.
/// Amounts are fixed at placement; afterwards only the status can change, along Figure 3 of the brief.
/// </summary>
public sealed class Order : Entity
{
    public const int MaxDistinctDishes = 20;
    public const int MinQuantity = 1;
    public const int MaxQuantity = 10;
    public const int CancellationReasonMaxLength = 250;

    /// <summary>The manager's path (US-13): each status has exactly one next status.</summary>
    private static readonly Dictionary<OrderStatus, OrderStatus> NextStatus = new()
    {
        [OrderStatus.Placed] = OrderStatus.Preparing,
        [OrderStatus.Preparing] = OrderStatus.OutForDelivery,
        [OrderStatus.OutForDelivery] = OrderStatus.Delivered,
    };

    private readonly List<OrderLine> _lines = [];

    private Order()
    {
    }

    private Order(Guid id, Guid customerId, Guid restaurantId, DateTimeOffset placedAt)
        : base(id)
    {
        CustomerId = customerId;
        RestaurantId = restaurantId;
        Status = OrderStatus.Placed;
        PlacedAt = placedAt;
        StatusChangedAt = placedAt;
    }

    public Guid CustomerId { get; private set; }

    public Guid RestaurantId { get; private set; }

    public OrderStatus Status { get; private set; }

    public DateTimeOffset PlacedAt { get; private set; }

    public DateTimeOffset StatusChangedAt { get; private set; }

    public decimal Subtotal { get; private set; }

    public decimal DeliveryFee { get; private set; }

    public decimal Total { get; private set; }

    /// <summary>US-16. Null for orders that are not cancelled, and for orders cancelled before Sprint 2.</summary>
    public string? CancellationReason { get; private set; }

    /// <summary>US-16. Null for orders that are not cancelled, and for orders cancelled before Sprint 2.</summary>
    public DateTimeOffset? CancelledAt { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

    public bool IsFinal => Status is OrderStatus.Delivered or OrderStatus.Cancelled;

    /// <summary>
    /// US-10. The caller has already established that the customer and restaurant exist (404s). This
    /// method enforces the business rules in the order of Figure 1 and prices the order.
    /// </summary>
    public static Order Place(
        Customer customer,
        Restaurant restaurant,
        IReadOnlyCollection<OrderItem> items,
        IReadOnlyCollection<Dish> dishes,
        DeliveryFeePolicy deliveryFeePolicy,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(restaurant);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(dishes);
        ArgumentNullException.ThrowIfNull(deliveryFeePolicy);
        GuardItems(items);

        if (!restaurant.IsOpen)
        {
            throw new BusinessRuleException($"Restaurant '{restaurant.Name}' is closed and is not accepting orders.");
        }

        var dishesById = dishes.ToDictionary(d => d.Id);
        var problems = new List<ProblemDish>();
        foreach (var item in items)
        {
            if (!dishesById.TryGetValue(item.DishId, out var dish) || dish.RestaurantId != restaurant.Id)
            {
                problems.Add(new ProblemDish(item.DishId, ProblemDishReason.NotOnMenu));
            }
            else if (!dish.IsAvailable)
            {
                problems.Add(new ProblemDish(item.DishId, ProblemDishReason.Unavailable));
            }
        }

        if (problems.Count > 0)
        {
            throw new DishesNotOrderableException(problems);
        }

        var order = new Order(Guid.CreateVersion7(), customer.Id, restaurant.Id, now);
        order._lines.AddRange(items.Select(item => OrderLine.Snapshot(dishesById[item.DishId], item.Quantity)));
        order.Subtotal = order._lines.Sum(line => line.LineTotal);
        order.DeliveryFee = deliveryFeePolicy.FeeFor(order.Subtotal);
        order.Total = order.Subtotal + order.DeliveryFee;
        return order;
    }

    /// <summary>US-13: moves exactly one step forward. Anything else conflicts with the current status (409).</summary>
    public void AdvanceTo(OrderStatus target, DateTimeOffset now)
    {
        if (IsFinal)
        {
            throw new ConflictException($"Order is {Status} and can no longer change status.");
        }

        var next = NextStatus[Status];
        if (target != next)
        {
            var hint = target == OrderStatus.Cancelled ? " Customers cancel orders through the cancel endpoint." : string.Empty;
            throw new ConflictException($"Order cannot move from {Status} to {target}; the next status is {next}.{hint}");
        }

        Status = target;
        StatusChangedAt = now;
    }

    /// <summary>US-14: only a Placed order can be cancelled. US-16: a reason is required and stored with the time.</summary>
    public void Cancel(string reason, DateTimeOffset now)
    {
        var trimmedReason = Guard.RequiredText(reason, nameof(reason), CancellationReasonMaxLength);

        if (Status != OrderStatus.Placed)
        {
            throw new ConflictException($"Order cannot be cancelled because it is {Status}; an order can only be cancelled while it is Placed.");
        }

        Status = OrderStatus.Cancelled;
        StatusChangedAt = now;
        CancellationReason = trimmedReason;
        CancelledAt = now;
    }

    private static void GuardItems(IReadOnlyCollection<OrderItem> items)
    {
        if (items.Count is < 1 or > MaxDistinctDishes)
        {
            throw new ArgumentException($"An order must contain 1 to {MaxDistinctDishes} different dishes.", nameof(items));
        }

        if (items.Select(i => i.DishId).Distinct().Count() != items.Count)
        {
            throw new ArgumentException("The same dish cannot appear twice in one order.", nameof(items));
        }

        if (items.Any(i => i.Quantity is < MinQuantity or > MaxQuantity))
        {
            throw new ArgumentException($"Each quantity must be between {MinQuantity} and {MaxQuantity}.", nameof(items));
        }
    }
}
