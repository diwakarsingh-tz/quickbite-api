using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Seeding;

/// <summary>
/// Sample data for trying the API on a fresh clone. Each part runs only while its table is empty,
/// so restarting the API never duplicates data. Everything is created through the domain factories.
/// </summary>
internal sealed class SampleDataSeeder(QuickBiteDbContext db, TimeProvider clock)
{
    private static readonly HashSet<string> VegetarianDishes =
    [
        "Paneer Tikka", "Gulab Jamun", "Masala Chai", "Medu Vada", "Masala Dosa", "Filter Coffee", "Sol Kadhi",
        "Dal Makhani", "Kulfi Falooda", "Cold Coffee", "Hummus Platter", "Quinoa Buddha Bowl", "Fresh Lime Soda",
    ];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (!await db.Set<Restaurant>().AnyAsync(cancellationToken))
        {
            SeedRestaurantsAndDishes();
        }

        if (!await db.Set<Customer>().AnyAsync(cancellationToken))
        {
            SeedCustomers();
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private void SeedRestaurantsAndDishes()
    {
        var now = clock.GetUtcNow();

        AddRestaurant("Spice Route", "Bengaluru", open: true, now.AddDays(-30),
            ("Paneer Tikka", "Chargrilled cottage cheese with mint chutney", 240m, DishCategory.Starter, true),
            ("Chicken Biryani", "Hyderabadi dum biryani with raita", 320m, DishCategory.MainCourse, true),
            ("Gulab Jamun", null, 90m, DishCategory.Dessert, true),
            ("Masala Chai", null, 40m, DishCategory.Beverage, true));

        AddRestaurant("Dosa Corner", "Bengaluru", open: true, now.AddDays(-25),
            ("Medu Vada", "Two crisp lentil doughnuts with sambar", 80m, DishCategory.Starter, true),
            ("Masala Dosa", "Rice crepe with spiced potato filling", 120m, DishCategory.MainCourse, true),
            ("Filter Coffee", null, 50m, DishCategory.Beverage, true));

        AddRestaurant("Coastal Curry House", "Mumbai", open: true, now.AddDays(-20),
            ("Prawn Koliwada", null, 380m, DishCategory.Starter, true),
            ("Malabar Fish Curry", "Kingfish in coconut gravy with rice", 450m, DishCategory.MainCourse, true),
            // Off sale: demonstrates the "dish unavailable" 422 when ordering.
            ("Lobster Thermidor", "Seasonal - ask before ordering", 1450m, DishCategory.MainCourse, false),
            ("Sol Kadhi", null, 70m, DishCategory.Beverage, true));

        AddRestaurant("Old Delhi Tandoor", "Delhi", open: true, now.AddDays(-15),
            ("Seekh Kebab", null, 280m, DishCategory.Starter, true),
            ("Butter Chicken", "With two butter naan", 420m, DishCategory.MainCourse, true),
            ("Dal Makhani", null, 260m, DishCategory.MainCourse, true),
            ("Kulfi Falooda", null, 150m, DishCategory.Dessert, true));

        // Closed: demonstrates the "restaurant closed" 422 when ordering.
        AddRestaurant("Pune Bakehouse", "Pune", open: false, now.AddDays(-10),
            ("Chocolate Truffle Cake", "Slice", 180m, DishCategory.Dessert, true),
            ("Cold Coffee", null, 120m, DishCategory.Beverage, true));

        AddRestaurant("Green Bowl", "Pune", open: true, now.AddDays(-5),
            ("Hummus Platter", "With pita and crudites", 260m, DishCategory.Starter, true),
            ("Quinoa Buddha Bowl", null, 340m, DishCategory.MainCourse, true),
            ("Fresh Lime Soda", null, 60m, DishCategory.Beverage, true));
    }

    private void SeedCustomers()
    {
        var now = clock.GetUtcNow();
        db.Add(Customer.Register("Asha Rao", Email.Create("asha.rao@example.com"), "9876543210", now.AddDays(-12)));
        db.Add(Customer.Register("Vikram Singh", Email.Create("vikram.singh@example.com"), "9123456780", now.AddDays(-8)));
        db.Add(Customer.Register("Meera Iyer", Email.Create("meera.iyer@example.com"), "9988776655", now.AddDays(-3)));
    }

    private void AddRestaurant(
        string name,
        string city,
        bool open,
        DateTimeOffset joinedAt,
        params (string Name, string? Description, decimal Price, DishCategory Category, bool Available)[] dishes)
    {
        var restaurant = Restaurant.Onboard(name, city, joinedAt);
        if (open)
        {
            restaurant.Open();
        }

        db.Add(restaurant);

        foreach (var spec in dishes)
        {
            var dish = Dish.Create(restaurant.Id, spec.Name, spec.Description, spec.Price, spec.Category, VegetarianDishes.Contains(spec.Name));
            if (!spec.Available)
            {
                dish.MarkUnavailable();
            }

            db.Add(dish);
        }
    }
}
