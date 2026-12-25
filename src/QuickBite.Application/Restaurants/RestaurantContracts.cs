using QuickBite.Application.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

public sealed record RestaurantResponse(Guid Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt)
{
    public static RestaurantResponse From(Restaurant restaurant) =>
        new(restaurant.Id, restaurant.Name, restaurant.City, restaurant.IsOpen, restaurant.JoinedAt);
}

public sealed record RestaurantDetailsResponse(
    Guid Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt, int AvailableDishCount);

public enum RestaurantSortField
{
    Name,
    JoinedAt,
}

public sealed record RestaurantListCriteria(
    string? City, bool? IsOpen, RestaurantSortField SortBy, SortDirection Direction, int Page, int PageSize);

/// <summary>Write-side port: loads and adds the Restaurant aggregate.</summary>
public interface IRestaurantRepository
{
    Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);

    void Add(Restaurant restaurant);
}

/// <summary>Read-side port: projections straight to response DTOs.</summary>
public interface IRestaurantReadService
{
    Task<RestaurantDetailsResponse?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<RestaurantResponse>> ListAsync(RestaurantListCriteria criteria, CancellationToken cancellationToken);
}
