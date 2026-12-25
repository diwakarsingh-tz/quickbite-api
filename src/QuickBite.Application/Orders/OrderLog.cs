using Microsoft.Extensions.Logging;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>Structured log events (message templates, source-generated - never string interpolation).</summary>
internal static partial class OrderLog
{
    [LoggerMessage(EventId = 1000, Level = LogLevel.Information,
        Message = "Order {OrderId} placed by customer {CustomerId} at restaurant {RestaurantId}: {LineCount} dishes, total {Total}")]
    public static partial void OrderPlaced(ILogger logger, Guid orderId, Guid customerId, Guid restaurantId, int lineCount, decimal total);

    [LoggerMessage(EventId = 1001, Level = LogLevel.Information,
        Message = "Order {OrderId} status changed from {FromStatus} to {ToStatus}")]
    public static partial void OrderStatusChanged(ILogger logger, Guid orderId, OrderStatus fromStatus, OrderStatus toStatus);
}
