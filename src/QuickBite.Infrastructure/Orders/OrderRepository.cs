using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Orders;

internal sealed class OrderRepository(QuickBiteDbContext db) : IOrderRepository
{
    // Owned lines load with the order: the aggregate is always loaded whole.
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Set<Order>().FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public void Add(Order order) => db.Add(order);
}
