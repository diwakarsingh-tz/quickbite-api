using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Orders;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Orders;

internal sealed class OrderReadService(QuickBiteDbContext db) : IOrderReadService
{
    public Task<OrderDetailsResponse?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        // One SQL statement: orders JOIN restaurants JOIN customers LEFT JOIN order_lines (US-11 AC3).
        (from o in db.Set<Order>().AsNoTracking()
         join r in db.Set<Restaurant>() on o.RestaurantId equals r.Id
         join c in db.Set<Customer>() on o.CustomerId equals c.Id
         where o.Id == id
         select new OrderDetailsResponse(
             o.Id,
             o.Status,
             new OrderRestaurantResponse(r.Id, r.Name),
             new OrderCustomerResponse(c.Id, c.FullName),
             o.PlacedAt,
             o.StatusChangedAt,
             o.Lines
                 .OrderBy(l => l.DishName).ThenBy(l => l.Id)
                 .Select(l => new OrderLineResponse(l.DishId, l.DishName, l.UnitPrice, l.Quantity, l.LineTotal))
                 .ToList(),
             o.Subtotal,
             o.DeliveryFee,
             o.Total,
             o.CancellationReason,
             o.CancelledAt))
        .FirstOrDefaultAsync(cancellationToken);

    public Task<PagedResult<OrderSummaryResponse>> ListForCustomerAsync(OrderHistoryCriteria criteria, CancellationToken cancellationToken)
    {
        var orders = db.Set<Order>().AsNoTracking().Where(o => o.CustomerId == criteria.CustomerId);
        if (criteria.Status is not null)
        {
            orders = orders.Where(o => o.Status == criteria.Status);
        }

        return (from o in orders
                join r in db.Set<Restaurant>() on o.RestaurantId equals r.Id
                orderby o.PlacedAt descending, o.Id descending
                select new OrderSummaryResponse(
                    o.Id, r.Name, o.Lines.Count, o.Lines.Sum(l => l.Quantity), o.Total, o.Status, o.PlacedAt))
            .ToPagedResultAsync(criteria.Page, criteria.PageSize, cancellationToken);
    }
}
