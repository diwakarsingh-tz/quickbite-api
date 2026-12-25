using Microsoft.EntityFrameworkCore;
using Npgsql;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;

namespace QuickBite.Infrastructure.Persistence;

internal sealed class UnitOfWork(QuickBiteDbContext db) : IUnitOfWork
{
    private static readonly Dictionary<string, string> UniqueConstraintMessages = new()
    {
        ["ix_customers_email"] = "A customer with this email address already exists.",
    };

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("The resource was changed by another request at the same time. Reload it and try again.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            // The pre-checks give the friendly message; this keeps the rule true under concurrent requests.
            var message = pg.ConstraintName is not null && UniqueConstraintMessages.TryGetValue(pg.ConstraintName, out var known)
                ? known
                : "The change conflicts with existing data.";
            throw new ConflictException(message);
        }
    }
}
