using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;

namespace QuickBite.Application.Orders;

/// <summary>US-14 · Cancel an order (only while it is Placed).</summary>
public sealed class CancelOrderHandler(
    IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock, ILogger<CancelOrderHandler> logger)
{
    public async Task<OrderStatusResponse> HandleAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken) ?? throw new NotFoundException("Order", orderId);
        var from = order.Status;

        order.Cancel(clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        OrderLog.OrderStatusChanged(logger, order.Id, from, order.Status);
        return OrderStatusResponse.From(order);
    }
}
