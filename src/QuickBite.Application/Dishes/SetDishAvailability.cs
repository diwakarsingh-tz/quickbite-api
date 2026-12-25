using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;

namespace QuickBite.Application.Dishes;

/// <summary>US-07 · Take a dish off sale (and back on).</summary>
public sealed record SetDishAvailabilityRequest(bool? IsAvailable);

public sealed class SetDishAvailabilityValidator : AbstractValidator<SetDishAvailabilityRequest>
{
    public SetDishAvailabilityValidator() => RuleFor(r => r.IsAvailable).NotNull();
}

public sealed class SetDishAvailabilityHandler(IRestaurantRepository restaurants, IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(Guid restaurantId, Guid dishId, SetDishAvailabilityRequest request, CancellationToken cancellationToken)
    {
        var dish = await dishes.GetRequiredAsync(restaurants, restaurantId, dishId, cancellationToken);

        if (request.IsAvailable!.Value)
        {
            dish.MarkAvailable();
        }
        else
        {
            dish.MarkUnavailable();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
