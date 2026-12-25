using QuickBite.Domain.Common;

namespace QuickBite.Domain.Customers;

/// <summary>A registered customer. Aggregate root. Customers are never deleted, so order history stays intact.</summary>
public sealed class Customer : Entity
{
    public const int PhoneNumberLength = 10;

    private Customer()
    {
    }

    private Customer(Guid id, string fullName, Email email, string phoneNumber, DateTimeOffset joinedAt)
        : base(id)
    {
        FullName = fullName;
        Email = email;
        PhoneNumber = phoneNumber;
        JoinedAt = joinedAt;
    }

    /// <summary>Required; the brief sets no length limit.</summary>
    public string FullName { get; private set; } = null!;

    public Email Email { get; private set; } = null!;

    public string PhoneNumber { get; private set; } = null!;

    public DateTimeOffset JoinedAt { get; private set; }

    public static Customer Register(string fullName, Email email, string phoneNumber, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(email);
        var phone = phoneNumber?.Trim();
        if (!IsValidPhoneNumber(phone))
        {
            throw new ArgumentException("Phone number must be exactly 10 digits.", nameof(phoneNumber));
        }

        return new Customer(Guid.CreateVersion7(), Guard.RequiredText(fullName, nameof(fullName)), email, phone!, now);
    }

    /// <summary>Exactly 10 ASCII digits. (Regex \d would also accept non-ASCII digits, so it is not used.)</summary>
    public static bool IsValidPhoneNumber(string? value) =>
        value is { Length: PhoneNumberLength } && value.All(char.IsAsciiDigit);
}
