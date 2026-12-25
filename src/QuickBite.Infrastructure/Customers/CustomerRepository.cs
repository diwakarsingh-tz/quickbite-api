using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Customers;
using QuickBite.Domain.Customers;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Customers;

internal sealed class CustomerRepository(QuickBiteDbContext db) : ICustomerRepository
{
    public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Set<Customer>().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Set<Customer>().AnyAsync(c => c.Id == id, cancellationToken);

    public Task<bool> IsEmailTakenAsync(Email email, CancellationToken cancellationToken) =>
        db.Set<Customer>().AnyAsync(c => c.Email == email, cancellationToken);

    public void Add(Customer customer) => db.Add(customer);
}
