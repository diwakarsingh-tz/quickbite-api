using QuickBite.Domain.Common;

namespace QuickBite.Application.Restaurants;

/// <summary>US-03 · View a restaurant.</summary>
public sealed class GetRestaurantHandler(IRestaurantReadService reads)
{
    public async Task<RestaurantDetailsResponse> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        await reads.GetDetailsAsync(id, cancellationToken) ?? throw new NotFoundException("Restaurant", id);
}
