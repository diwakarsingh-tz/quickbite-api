namespace QuickBite.Domain.Common;

/// <summary>
/// Invariant guards. Request validators reject bad input with 400 before it reaches the domain,
/// so a guard that fires signals a programming error and surfaces as 500 (constitution IV).
/// </summary>
public static class Guard
{
    public static string RequiredText(string? value, string name, int? maxLength = null)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{name} is required.", name);
        }

        var trimmed = value.Trim();
        if (maxLength is not null && trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{name} must be at most {maxLength} characters.", name);
        }

        return trimmed;
    }

    public static string? OptionalText(string? value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length > maxLength
            ? throw new ArgumentException($"{name} must be at most {maxLength} characters.", name)
            : trimmed;
    }

    public static Guid NotEmpty(Guid value, string name) =>
        value == Guid.Empty ? throw new ArgumentException($"{name} is required.", name) : value;
}
