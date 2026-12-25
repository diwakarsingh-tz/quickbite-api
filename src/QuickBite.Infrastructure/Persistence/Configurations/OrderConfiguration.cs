using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Subtotal).HasPrecision(12, Money.Scale);
        builder.Property(o => o.DeliveryFee).HasPrecision(10, Money.Scale);
        builder.Property(o => o.Total).HasPrecision(12, Money.Scale);
        builder.Property(o => o.CancellationReason).HasMaxLength(Order.CancellationReasonMaxLength); // nullable: US-16 AC4
        builder.Ignore(o => o.IsFinal);

        // History is permanent: neither a customer nor a restaurant with orders can be deleted.
        builder.HasOne<Customer>().WithMany().HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Restaurant>().WithMany().HasForeignKey(o => o.RestaurantId).OnDelete(DeleteBehavior.Restrict);

        // Order history: newest first per customer.
        builder.HasIndex(o => new { o.CustomerId, o.PlacedAt }).IsDescending(false, true);

        // Optimistic concurrency on PostgreSQL's xmin system column: two simultaneous status changes cannot both win.
        builder.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").IsRowVersion();

        builder.OwnsMany(o => o.Lines, line =>
        {
            line.ToTable("order_lines");
            line.WithOwner().HasForeignKey("OrderId");
            line.HasKey(l => l.Id);
            line.Property(l => l.Id).ValueGeneratedNever();
            line.Property(l => l.DishName).HasMaxLength(Dish.NameMaxLength).IsRequired();
            line.Property(l => l.UnitPrice).HasPrecision(Dish.PricePrecision, Money.Scale);
            line.Property(l => l.LineTotal).HasPrecision(10, Money.Scale);
            line.HasOne<Dish>().WithMany().HasForeignKey(l => l.DishId).OnDelete(DeleteBehavior.Restrict);
            line.HasIndex("OrderId", nameof(OrderLine.DishId)).IsUnique(); // the same dish never twice in one order
        });
        builder.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
