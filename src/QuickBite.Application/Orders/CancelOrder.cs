using FluentValidation;
using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>US-14 · Cancel an order (only while it is Placed). US-16: a reason is required.</summary>
public sealed record CancelOrderRequest(string? Reason);

public sealed class CancelOrderValidator : AbstractValidator<CancelOrderRequest>
{
    public CancelOrderValidator() =>
        RuleFor(r => r.Reason).NotEmpty().MaxTrimmedLength(Order.CancellationReasonMaxLength);
}

public sealed class CancelOrderHandler(
    IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock, ILogger<CancelOrderHandler> logger)
{
    public async Task<OrderStatusResponse> HandleAsync(Guid orderId, CancelOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken) ?? throw new NotFoundException("Order", orderId);
        var from = order.Status;

        order.Cancel(request.Reason!, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        OrderLog.OrderStatusChanged(logger, order.Id, from, order.Status);
        return OrderStatusResponse.From(order);
    }
}
