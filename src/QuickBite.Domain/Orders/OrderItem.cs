namespace QuickBite.Domain.Orders;

/// <summary>One requested dish and its quantity, before the order is priced.</summary>
public sealed record OrderItem(Guid DishId, int Quantity);
