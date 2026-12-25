using System.Net.Mail;

namespace QuickBite.Domain.Customers;

/// <summary>
/// An email address, normalised to lower case so "one email, one customer" holds in any letter case
/// (US-09 AC2). Validity is decided by the framework's RFC 5322 parser, not a hand-written regex.
/// </summary>
public sealed record Email
{
    /// <summary>The longest deliverable address (RFC 5321).</summary>
    public const int MaxLength = 254;

    private Email(string value) => Value = value;

    public string Value { get; }

    public static bool IsValid(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return false;
        }

        var trimmed = candidate.Trim();

        // The parsed address must equal the input: rejects display names ("Asha <a@x.com>") and embedded spaces.
        return trimmed.Length <= MaxLength
               && MailAddress.TryCreate(trimmed, out var parsed)
               && parsed.Address == trimmed;
    }

    public static Email Create(string candidate) =>
        IsValid(candidate)
            ? new Email(candidate.Trim().ToLowerInvariant())
            : throw new ArgumentException("Email is not a valid address.", nameof(candidate));

    public override string ToString() => Value;
}
