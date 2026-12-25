using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Orders;
using QuickBite.Infrastructure.Customers;
using QuickBite.Infrastructure.Orders;
using QuickBite.Application.Dishes;
using QuickBite.Application.Restaurants;
using QuickBite.Infrastructure.Dishes;
using QuickBite.Infrastructure.Persistence;
using QuickBite.Infrastructure.Restaurants;
using QuickBite.Infrastructure.Seeding;

namespace QuickBite.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // The connection string is read when the context is first built, so test hosts can override it.
        services.AddDbContext<QuickBiteDbContext>((provider, options) => options
            .UseNpgsql(provider.GetRequiredService<IConfiguration>().GetConnectionString("QuickBite")
                       ?? throw new InvalidOperationException("Connection string 'QuickBite' is not configured."))
            .UseSnakeCaseNamingConvention());

        services.AddSingleton<TimeProvider, MicrosecondPrecisionTimeProvider>();
        services.AddOptions<DatabaseOptions>().BindConfiguration(DatabaseOptions.SectionName);
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<SampleDataSeeder>();

        services.AddScoped<IRestaurantRepository, RestaurantRepository>();
        services.AddScoped<IRestaurantReadService, RestaurantReadService>();
        services.AddScoped<IDishRepository, DishRepository>();
        services.AddScoped<IDishReadService, DishReadService>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderReadService, OrderReadService>();

        return services;
    }

    /// <summary>Applies pending migrations and seeds sample data, as configured (fresh-clone rule).</summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

        if (options.ApplyMigrationsOnStartup)
        {
            await scope.ServiceProvider.GetRequiredService<QuickBiteDbContext>().Database.MigrateAsync(cancellationToken);
        }

        if (options.SeedSampleData)
        {
            await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>().SeedAsync(cancellationToken);
        }
    }
}
