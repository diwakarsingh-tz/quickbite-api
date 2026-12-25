using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

/// <summary>
/// Body of US-05 (add) and US-06 (edit): the same rules apply to both (US-06 AC1).
/// <see cref="IsVegetarian"/> (US-15) is optional: omitted on add means false; omitted on edit keeps the current value.
/// </summary>
public sealed record DishRequest(string? Name, string? Description, decimal? Price, DishCategory? Category, bool? IsVegetarian = null);

public sealed class DishRequestValidator : AbstractValidator<DishRequest>
{
    public DishRequestValidator()
    {
        RuleFor(d => d.Name).NotEmpty().MaxTrimmedLength(Dish.NameMaxLength);
        RuleFor(d => d.Description).MaxTrimmedLength(Dish.DescriptionMaxLength);
        RuleFor(d => d.Price)
            .NotNull()
            .GreaterThan(0m)
            .LessThanOrEqualTo(Dish.MaxPrice)
            // Brief: amounts are INR "accurate to 2 decimal places" - 99.999 is not a valid amount and is never rounded.
            .PrecisionScale(Dish.PricePrecision, Money.Scale, ignoreTrailingZeros: true)
            .WithMessage("'{PropertyName}' must have at most 2 decimal places.");
        RuleFor(d => d.Category).NotNull().IsInEnum();
    }
}
