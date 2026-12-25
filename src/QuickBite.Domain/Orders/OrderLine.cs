using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Domain.Orders;

/// <summary>
/// One dish in an order, with its name and unit price COPIED at placement (US-10 AC7). Owned by
/// <see cref="Order"/>: created only by <see cref="Order.Place"/>, never modified afterwards, so what
/// the customer was charged can never change.
/// </summary>
public sealed class OrderLine : Entity
{
    private OrderLine()
    {
    }

    private OrderLine(Guid id, Guid dishId, string dishName, decimal unitPrice, int quantity)
        : base(id)
    {
        DishId = dishId;
        DishName = dishName;
        UnitPrice = unitPrice;
        Quantity = quantity;
        LineTotal = unitPrice * quantity;
    }

    public Guid DishId { get; private set; }

    public string DishName { get; private set; } = null!;

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal LineTotal { get; private set; }

    internal static OrderLine Snapshot(Dish dish, int quantity) =>
        new(Guid.CreateVersion7(), dish.Id, dish.Name, dish.Price, quantity);
}
