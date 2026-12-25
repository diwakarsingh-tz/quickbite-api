using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>US-12 · See my order history.</summary>
public sealed class ListCustomerOrdersQuery : PagedQuery
{
    public string? Status { get; init; }
}

public sealed class ListCustomerOrdersValidator : AbstractValidator<ListCustomerOrdersQuery>
{
    public ListCustomerOrdersValidator()
    {
        this.AddPagingRules();
        RuleFor(q => q.Status).EnumName<ListCustomerOrdersQuery, OrderStatus>();
    }
}

public sealed class ListCustomerOrdersHandler(ICustomerRepository customers, IOrderReadService reads)
{
    public async Task<PagedResult<OrderSummaryResponse>> HandleAsync(
        Guid customerId, ListCustomerOrdersQuery query, CancellationToken cancellationToken)
    {
        // Unknown customer is 404; a known customer with no orders gets an empty page (US-12 AC4).
        if (!await customers.ExistsAsync(customerId, cancellationToken))
        {
            throw new NotFoundException("Customer", customerId);
        }

        var criteria = new OrderHistoryCriteria(
            customerId, ValidationRules.ParseEnumName<OrderStatus>(query.Status), query.Page, query.PageSize);

        return await reads.ListForCustomerAsync(criteria, cancellationToken);
    }
}
