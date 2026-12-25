using QuickBite.Domain.Common;

namespace QuickBite.Domain.Orders;

public enum ProblemDishReason
{
    /// <summary>The dish does not exist or belongs to a different restaurant.</summary>
    NotOnMenu,

    /// <summary>The dish is currently off sale.</summary>
    Unavailable,
}

public sealed record ProblemDish(Guid DishId, ProblemDishReason Reason);

/// <summary>US-10 AC6: the order is rejected (422) and the response names every problem dish.</summary>
public sealed class DishesNotOrderableException(IReadOnlyList<ProblemDish> problemDishes)
    : BusinessRuleException("Some dishes cannot be ordered from this restaurant.")
{
    public IReadOnlyList<ProblemDish> ProblemDishes { get; } = problemDishes;

    public override IReadOnlyDictionary<string, object?> Details => new Dictionary<string, object?>
    {
        ["problemDishes"] = ProblemDishes.Select(p => new { dishId = p.DishId, reason = p.Reason.ToString() }).ToList(),
    };
}
