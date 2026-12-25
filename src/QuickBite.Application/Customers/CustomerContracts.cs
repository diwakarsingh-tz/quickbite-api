using QuickBite.Domain.Customers;

namespace QuickBite.Application.Customers;

public sealed record CustomerResponse(Guid Id, string FullName, string Email, string PhoneNumber, DateTimeOffset JoinedAt)
{
    public static CustomerResponse From(Customer customer) =>
        new(customer.Id, customer.FullName, customer.Email.Value, customer.PhoneNumber, customer.JoinedAt);
}

/// <summary>Write-side port for the Customer aggregate.</summary>
public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> IsEmailTakenAsync(Email email, CancellationToken cancellationToken);

    void Add(Customer customer);
}
