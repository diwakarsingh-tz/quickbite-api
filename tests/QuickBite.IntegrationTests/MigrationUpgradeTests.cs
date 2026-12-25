using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Infrastructure.Persistence;
using QuickBite.IntegrationTests.Infrastructure;

namespace QuickBite.IntegrationTests;

/// <summary>
/// Sprint 2 rule: "Treat Sprint 1 as already live in production: the existing database and its data must be
/// upgraded, never recreated." This builds a database at the sprint-1 schema, fills it with Sprint 1 data,
/// then applies the Sprint 2 migrations on top and checks nothing was lost.
/// </summary>
public sealed class MigrationUpgradeTests(QuickBiteApiFactory factory) : ApiTestBase(factory)
{
    private const string LastSprint1Migration = "AddCustomersAndOrders";

    [Fact]
    public async Task Sprint2_upgrades_a_live_Sprint1_database_in_place_without_losing_data()
    {
        var connectionString = new NpgsqlConnectionStringBuilder(Factory.ConnectionString)
        {
            Database = "upgrade_" + Guid.NewGuid().ToString("N"),
        }.ConnectionString;
        var options = new DbContextOptionsBuilder<QuickBiteDbContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        await using (var sprint1 = new QuickBiteDbContext(options))
        {
            await sprint1.GetService<IMigrator>().MigrateAsync(LastSprint1Migration);

            // Rows written by the Sprint 1 API, in the Sprint 1 schema (no is_vegetarian, no cancellation columns).
            await sprint1.Database.ExecuteSqlRawAsync("""
                INSERT INTO restaurants (id, name, city, is_open, joined_at)
                VALUES ('11111111-1111-1111-1111-111111111111', 'Spice Route', 'Bengaluru', true, '2026-12-01T10:00:00Z');
                INSERT INTO dishes (id, restaurant_id, name, description, price, category, is_available)
                VALUES ('22222222-2222-2222-2222-222222222222', '11111111-1111-1111-1111-111111111111', 'Paneer Tikka', 'Chargrilled', 240.00, 'Starter', true);
                INSERT INTO customers (id, full_name, email, phone_number, joined_at)
                VALUES ('33333333-3333-3333-3333-333333333333', 'Asha Rao', 'asha@example.com', '9876543210', '2026-12-02T10:00:00Z');
                INSERT INTO orders (id, customer_id, restaurant_id, status, placed_at, status_changed_at, subtotal, delivery_fee, total)
                VALUES ('44444444-4444-4444-4444-444444444444', '33333333-3333-3333-3333-333333333333', '11111111-1111-1111-1111-111111111111',
                        'Cancelled', '2026-12-03T10:00:00Z', '2026-12-03T10:05:00Z', 480.00, 40.00, 520.00);
                INSERT INTO order_lines (id, order_id, dish_id, dish_name, unit_price, quantity, line_total)
                VALUES ('55555555-5555-5555-5555-555555555555', '44444444-4444-4444-4444-444444444444', '22222222-2222-2222-2222-222222222222',
                        'Paneer Tikka', 240.00, 2, 480.00);
                """);
        }

        await using var upgraded = new QuickBiteDbContext(options);
        await upgraded.Database.MigrateAsync(); // Sprint 2 migrations on top of the live data

        Assert.Empty(await upgraded.Database.GetPendingMigrationsAsync());

        var dish = await upgraded.Set<Dish>().SingleAsync();
        Assert.Equal(("Paneer Tikka", "Chargrilled", 240.00m, true), (dish.Name, dish.Description, dish.Price, dish.IsAvailable));
        Assert.False(dish.IsVegetarian); // US-15 AC2: existing dishes are not vegetarian

        var order = await upgraded.Set<Order>().SingleAsync();
        Assert.Equal((OrderStatus.Cancelled, 520.00m), (order.Status, order.Total));
        Assert.Null(order.CancellationReason); // US-16 AC4: still valid, with no reason or time
        Assert.Null(order.CancelledAt);
        Assert.Equal(("Paneer Tikka", 240.00m, 2, 480.00m), (order.Lines[0].DishName, order.Lines[0].UnitPrice, order.Lines[0].Quantity, order.Lines[0].LineTotal));
    }
}
