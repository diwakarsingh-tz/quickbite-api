using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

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

        return services;
    }
}
