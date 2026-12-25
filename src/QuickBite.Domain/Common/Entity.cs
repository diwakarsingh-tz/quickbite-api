namespace QuickBite.Domain.Common;

/// <summary>Base type for every entity: identity is a UUID v7 assigned by the domain when the entity is created.</summary>
public abstract class Entity
{
    protected Entity(Guid id) => Id = id;

    // Required by EF Core when materialising from the database.
    protected Entity()
    {
    }

    public Guid Id { get; private init; }
}
