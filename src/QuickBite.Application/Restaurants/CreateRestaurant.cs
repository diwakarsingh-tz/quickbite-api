using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

/// <summary>US-01 · Onboard a restaurant.</summary>
public sealed record CreateRestaurantRequest(string? Name, string? City);

public sealed class CreateRestaurantValidator : AbstractValidator<CreateRestaurantRequest>
{
    public CreateRestaurantValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaxTrimmedLength(Restaurant.NameMaxLength);
        RuleFor(r => r.City).NotEmpty();
    }
}

public sealed class CreateRestaurantHandler(IRestaurantRepository restaurants, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<RestaurantResponse> HandleAsync(CreateRestaurantRequest request, CancellationToken cancellationToken)
    {
        var restaurant = Restaurant.Onboard(request.Name!, request.City!, clock.GetUtcNow());

        restaurants.Add(restaurant);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return RestaurantResponse.From(restaurant);
    }
}
