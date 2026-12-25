using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
[Produces("application/json")]
public sealed class RestaurantsController : ControllerBase
{
    /// <summary>US-01 · Onboard a restaurant.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RestaurantResponse>> Create(
        CreateRestaurantRequest request, [FromServices] CreateRestaurantHandler handler, CancellationToken cancellationToken)
    {
        var restaurant = await handler.HandleAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = restaurant.Id }, restaurant);
    }

    /// <summary>US-02 · Browse restaurants.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<RestaurantResponse>> List(
        [FromQuery] ListRestaurantsQuery query, [FromServices] ListRestaurantsHandler handler, CancellationToken cancellationToken) =>
        handler.HandleAsync(query, cancellationToken);

    /// <summary>US-03 · View a restaurant.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<RestaurantDetailsResponse> Get(
        Guid id, [FromServices] GetRestaurantHandler handler, CancellationToken cancellationToken) =>
        handler.HandleAsync(id, cancellationToken);

    /// <summary>US-04 · Open or close a restaurant.</summary>
    [HttpPatch("{id}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetStatus(
        Guid id, SetRestaurantStatusRequest request, [FromServices] SetRestaurantStatusHandler handler, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(id, request, cancellationToken);
        return NoContent();
    }
}
