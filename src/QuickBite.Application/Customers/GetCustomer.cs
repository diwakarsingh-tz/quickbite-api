using QuickBite.Domain.Common;

namespace QuickBite.Application.Customers;

/// <summary>Fetch one customer: the target of the Location header returned by US-09.</summary>
public sealed class GetCustomerHandler(ICustomerRepository customers)
{
    public async Task<CustomerResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var customer = await customers.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException("Customer", id);
        return CustomerResponse.From(customer);
    }
}
