using QuickBite.Domain.Common;

namespace QuickBite.Domain.Restaurants;

/// <summary>A restaurant listed on QuickBite. Aggregate root.</summary>
public sealed class Restaurant : Entity
{
    public const int NameMaxLength = 100;

    private Restaurant()
    {
    }

    private Restaurant(Guid id, string name, string city, DateTimeOffset joinedAt)
        : base(id)
    {
        Name = name;
        City = city;
        JoinedAt = joinedAt;
        IsOpen = false; // US-01 AC2: a new restaurant starts closed.
    }

    public string Name { get; private set; } = null!;

    /// <summary>Required; the brief sets no length limit.</summary>
    public string City { get; private set; } = null!;

    public bool IsOpen { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }

    public static Restaurant Onboard(string name, string city, DateTimeOffset now) =>
        new(Guid.CreateVersion7(),
            Guard.RequiredText(name, nameof(name), NameMaxLength),
            Guard.RequiredText(city, nameof(city)),
            now);

    /// <summary>Idempotent: opening an open restaurant changes nothing.</summary>
    public void Open() => IsOpen = true;

    /// <summary>Idempotent. Orders already placed are unaffected (US-04 AC3).</summary>
    public void Close() => IsOpen = false;
}
