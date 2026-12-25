using QuickBite.Domain.Common;

namespace QuickBite.Application.Orders;

/// <summary>US-11 · View an order.</summary>
public sealed class GetOrderHandler(IOrderReadService reads)
{
    public async Task<OrderDetailsResponse> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        await reads.GetDetailsAsync(id, cancellationToken) ?? throw new NotFoundException("Order", id);
}
