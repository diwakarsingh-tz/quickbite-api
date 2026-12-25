using FluentValidation;
using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>US-13 · Move an order forward. The manager names the target status.</summary>
public sealed record AdvanceOrderStatusRequest(OrderStatus? Status);

/// <summary>Shape only (400). Whether the change is allowed depends on the current status, so refusals are 409s from the domain.</summary>
public sealed class AdvanceOrderStatusValidator : AbstractValidator<AdvanceOrderStatusRequest>
{
    public AdvanceOrderStatusValidator() => RuleFor(r => r.Status).NotNull().IsInEnum();
}

public sealed class AdvanceOrderStatusHandler(
    IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock, ILogger<AdvanceOrderStatusHandler> logger)
{
    public async Task<OrderStatusResponse> HandleAsync(Guid orderId, AdvanceOrderStatusRequest request, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken) ?? throw new NotFoundException("Order", orderId);
        var from = order.Status;

        order.AdvanceTo(request.Status!.Value, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken); // concurrency token: a simultaneous change gets 409

        OrderLog.OrderStatusChanged(logger, order.Id, from, order.Status);
        return OrderStatusResponse.From(order);
    }
}
