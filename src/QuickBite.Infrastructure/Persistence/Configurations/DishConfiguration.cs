using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Persistence.Configurations;

internal sealed class DishConfiguration : IEntityTypeConfiguration<Dish>
{
    public void Configure(EntityTypeBuilder<Dish> builder)
    {
        builder.ToTable("dishes");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.Name).HasMaxLength(Dish.NameMaxLength).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(Dish.DescriptionMaxLength);
        builder.Property(d => d.Price).HasPrecision(Dish.PricePrecision, Money.Scale);
        builder.Property(d => d.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.IsAvailable).IsRequired();
        builder.Property(d => d.IsVegetarian).IsRequired().HasDefaultValue(false); // US-15 AC2: existing dishes become not vegetarian

        // Reference by id only (no navigation). RESTRICT: a restaurant with dishes can never be deleted.
        builder.HasOne<Restaurant>().WithMany().HasForeignKey(d => d.RestaurantId).OnDelete(DeleteBehavior.Restrict);
    }
}
