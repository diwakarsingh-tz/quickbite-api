namespace QuickBite.Application.Common;

/// <summary>Commits the changes made to aggregates in one transaction.</summary>
public interface IUnitOfWork
{
    /// <summary>Saves all changes. Unique-key and concurrency violations surface as <c>ConflictException</c>.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
