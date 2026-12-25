using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

/// <summary>US-08 · Browse a restaurant's menu.</summary>
public sealed class ListMenuQuery : PagedQuery
{
    public string? Category { get; init; }

    public decimal? MaxPrice { get; init; }

    /// <summary>true shows only available dishes; omitted or false shows the whole menu.</summary>
    public bool? AvailableOnly { get; init; }

    /// <summary>US-15: true shows only vegetarian dishes.</summary>
    public bool? VegetarianOnly { get; init; }

    public string? SortBy { get; init; }

    public string? SortDirection { get; init; }
}

public sealed class ListMenuValidator : AbstractValidator<ListMenuQuery>
{
    public ListMenuValidator()
    {
        this.AddPagingRules();
        RuleFor(q => q.Category).EnumName<ListMenuQuery, DishCategory>();
        RuleFor(q => q.MaxPrice).GreaterThan(0m);
        RuleFor(q => q.SortBy).OneOf("name", "price");
        RuleFor(q => q.SortDirection).EnumName<ListMenuQuery, SortDirection>();
    }
}

public sealed class ListMenuHandler(IRestaurantRepository restaurants, IDishReadService reads)
{
    public async Task<PagedResult<DishSummary>> HandleAsync(Guid restaurantId, ListMenuQuery query, CancellationToken cancellationToken)
    {
        await restaurants.EnsureExistsAsync(restaurantId, cancellationToken);

        var criteria = new MenuCriteria(
            restaurantId,
            ValidationRules.ParseEnumName<DishCategory>(query.Category),
            query.MaxPrice,
            query.AvailableOnly ?? false,
            query.VegetarianOnly ?? false,
            string.Equals(query.SortBy?.Trim(), "price", StringComparison.OrdinalIgnoreCase) ? MenuSortField.Price : MenuSortField.Name,
            ValidationRules.ParseDirection(query.SortDirection),
            query.Page,
            query.PageSize);

        return await reads.ListMenuAsync(criteria, cancellationToken);
    }
}
