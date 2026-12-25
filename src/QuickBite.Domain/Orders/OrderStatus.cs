namespace QuickBite.Domain.Orders;

public enum OrderStatus
{
    Placed,
    Preparing,
    OutForDelivery,
    Delivered,
    Cancelled,
}
