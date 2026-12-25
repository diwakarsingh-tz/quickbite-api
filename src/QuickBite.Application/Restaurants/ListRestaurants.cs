using FluentValidation;
using QuickBite.Application.Common;

namespace QuickBite.Application.Restaurants;

/// <summary>US-02 · Browse restaurants.</summary>
public sealed class ListRestaurantsQuery : PagedQuery
{
    public string? City { get; init; }

    public bool? IsOpen { get; init; }

    public string? SortBy { get; init; }

    public string? SortDirection { get; init; }
}

public sealed class ListRestaurantsValidator : AbstractValidator<ListRestaurantsQuery>
{
    public ListRestaurantsValidator()
    {
        this.AddPagingRules();
        RuleFor(q => q.SortBy).OneOf("name", "joinedAt");
        RuleFor(q => q.SortDirection).EnumName<ListRestaurantsQuery, SortDirection>();
    }
}

public sealed class ListRestaurantsHandler(IRestaurantReadService reads)
{
    public Task<PagedResult<RestaurantResponse>> HandleAsync(ListRestaurantsQuery query, CancellationToken cancellationToken)
    {
        var criteria = new RestaurantListCriteria(
            string.IsNullOrWhiteSpace(query.City) ? null : query.City.Trim(),
            query.IsOpen,
            string.Equals(query.SortBy?.Trim(), "joinedAt", StringComparison.OrdinalIgnoreCase)
                ? RestaurantSortField.JoinedAt
                : RestaurantSortField.Name,
            ValidationRules.ParseDirection(query.SortDirection),
            query.Page,
            query.PageSize);

        return reads.ListAsync(criteria, cancellationToken);
    }
}
