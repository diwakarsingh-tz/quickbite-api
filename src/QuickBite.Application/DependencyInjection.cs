using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using QuickBite.Application.Orders;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // One handler class per use case, injected straight into controllers (no mediator).
        foreach (var handler in assembly.GetTypes().Where(t =>
                     t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith("Handler", StringComparison.Ordinal)))
        {
            services.AddScoped(handler);
        }

        services.AddOptions<DeliveryFeeOptions>()
            .BindConfiguration(DeliveryFeeOptions.SectionName)
            .Validate(
                o => o.Amount is >= 0 && o.FreeDeliveryThreshold is >= 0
                     && Money.HasValidScale(o.Amount.Value) && Money.HasValidScale(o.FreeDeliveryThreshold.Value),
                "DeliveryFee:Amount and DeliveryFee:FreeDeliveryThreshold must be set to non-negative amounts with at most 2 decimal places.")
            .ValidateOnStart();

        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<DeliveryFeeOptions>>().Value;
            return new DeliveryFeePolicy(options.Amount!.Value, options.FreeDeliveryThreshold!.Value);
        });

        return services;
    }
}
