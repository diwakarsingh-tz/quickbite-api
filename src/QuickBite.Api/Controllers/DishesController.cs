using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Dishes;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/restaurants/{restaurantId}/dishes")]
[Produces("application/json")]
public sealed class DishesController : ControllerBase
{
    /// <summary>US-05 · Add a dish to the menu.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DishResponse>> Add(
        Guid restaurantId, DishRequest request, [FromServices] AddDishHandler handler, CancellationToken cancellationToken)
    {
        var dish = await handler.HandleAsync(restaurantId, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { restaurantId, dishId = dish.Id }, dish);
    }

    /// <summary>US-08 · Browse a restaurant's menu.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<PagedResult<DishSummary>> List(
        Guid restaurantId, [FromQuery] ListMenuQuery query, [FromServices] ListMenuHandler handler, CancellationToken cancellationToken) =>
        handler.HandleAsync(restaurantId, query, cancellationToken);

    /// <summary>Fetch one dish (the Location of a created dish).</summary>
    [HttpGet("{dishId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<DishResponse> Get(
        Guid restaurantId, Guid dishId, [FromServices] GetDishHandler handler, CancellationToken cancellationToken) =>
        handler.HandleAsync(restaurantId, dishId, cancellationToken);

    /// <summary>US-06 · Edit a dish.</summary>
    [HttpPut("{dishId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<DishResponse> Edit(
        Guid restaurantId, Guid dishId, DishRequest request, [FromServices] EditDishHandler handler, CancellationToken cancellationToken) =>
        handler.HandleAsync(restaurantId, dishId, request, cancellationToken);

    /// <summary>US-07 · Take a dish off sale, or put it back.</summary>
    [HttpPatch("{dishId}/availability")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetAvailability(
        Guid restaurantId, Guid dishId, SetDishAvailabilityRequest request,
        [FromServices] SetDishAvailabilityHandler handler, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(restaurantId, dishId, request, cancellationToken);
        return NoContent();
    }
}
