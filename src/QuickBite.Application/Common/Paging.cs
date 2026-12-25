using FluentValidation;

namespace QuickBite.Application.Common;

public static class Paging
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

/// <summary>Paging parameters shared by every list endpoint.</summary>
public abstract class PagedQuery
{
    public int Page { get; init; } = Paging.DefaultPage;

    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

public enum SortDirection
{
    Asc,
    Desc,
}

public static class ValidationRules
{
    public static void AddPagingRules<T>(this AbstractValidator<T> validator)
        where T : PagedQuery
    {
        validator.RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        validator.RuleFor(q => q.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }

    /// <summary>Accepts only the listed names (case-insensitive). Numbers are rejected even if they match an enum value.</summary>
    public static IRuleBuilderOptions<T, string?> OneOf<T>(this IRuleBuilder<T, string?> rule, params string[] allowed) =>
        rule.Must(value => value is null || allowed.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage($"'{{PropertyName}}' must be one of: {string.Join(", ", allowed)}.");

    public static IRuleBuilderOptions<T, string?> EnumName<T, TEnum>(this IRuleBuilder<T, string?> rule)
        where TEnum : struct, Enum =>
        rule.OneOf(Enum.GetNames<TEnum>());

    public static TEnum? ParseEnumName<TEnum>(string? value)
        where TEnum : struct, Enum =>
        string.IsNullOrWhiteSpace(value) ? null : Enum.Parse<TEnum>(value.Trim(), ignoreCase: true);

    public static SortDirection ParseDirection(string? value) =>
        ParseEnumName<SortDirection>(value) ?? SortDirection.Asc;
}
