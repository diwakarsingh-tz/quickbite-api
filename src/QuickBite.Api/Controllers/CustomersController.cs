using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Orders;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Produces("application/json")]
public sealed class CustomersController : ControllerBase
{
    /// <summary>US-09 · Sign up as a customer.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerResponse>> Register(
        RegisterCustomerRequest request, [FromServices] RegisterCustomerHandler handler, CancellationToken cancellationToken)
    {
        var customer = await handler.HandleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = customer.Id }, customer);
    }

    /// <summary>Fetch one customer (the Location of a new sign-up).</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<CustomerResponse> Get(Guid id, [FromServices] GetCustomerHandler handler, CancellationToken cancellationToken) =>
        handler.HandleAsync(id, cancellationToken);

    /// <summary>US-12 · See my order history.</summary>
    [HttpGet("{id}/orders")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<PagedResult<OrderSummaryResponse>> Orders(
        Guid id, [FromQuery] ListCustomerOrdersQuery query, [FromServices] ListCustomerOrdersHandler handler, CancellationToken cancellationToken) =>
        handler.HandleAsync(id, query, cancellationToken);
}
