using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;

namespace QuickBite.Application.Restaurants;

/// <summary>US-04 · Open or close a restaurant.</summary>
public sealed record SetRestaurantStatusRequest(bool? IsOpen);

public sealed class SetRestaurantStatusValidator : AbstractValidator<SetRestaurantStatusRequest>
{
    public SetRestaurantStatusValidator() => RuleFor(r => r.IsOpen).NotNull();
}

public sealed class SetRestaurantStatusHandler(IRestaurantRepository restaurants, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(Guid restaurantId, SetRestaurantStatusRequest request, CancellationToken cancellationToken)
    {
        var restaurant = await restaurants.GetByIdAsync(restaurantId, cancellationToken)
                         ?? throw new NotFoundException("Restaurant", restaurantId);

        if (request.IsOpen!.Value)
        {
            restaurant.Open();
        }
        else
        {
            restaurant.Close();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
