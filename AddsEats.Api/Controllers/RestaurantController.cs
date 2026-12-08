using AddsEats.Api.Common;
using AddsEats.Api.Constants;
using AddsEats.Api.DTOs;
using AddsEats.Api.Services.RestaurantServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddsEats.Api.Controllers;

/// <summary>
/// Discover restaurants, browse menus, and manage the restaurant catalog (Admin).
/// </summary>
[ApiController]
[Authorize]
[Route("api/restaurants")]
[Produces("application/json")]
public class RestaurantController(IRestaurantServices restaurantServices) : ControllerBase
{
    /// <summary>
    /// Returns a paginated, searchable list of restaurants.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResult<RestaurantDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResult<RestaurantDTO>>> GetRestaurants(
        [FromQuery] RestaurantQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await restaurantServices.GetAllAsync(query, cancellationToken));
    }

    /// <summary>
    /// Returns all restaurants that are currently open for orders.
    /// </summary>
    // [Authorize(Policy = "VerifiedCustomer")]
    [HttpGet("active")]
    [ProducesResponseType(typeof(List<RestaurantDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<RestaurantDTO>>> GetActiveRestaurants(
        CancellationToken cancellationToken)
    {
        return Ok(await restaurantServices.GetActiveAsync(cancellationToken));
    }

    /// <summary>
    /// Returns a single restaurant by its id.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RestaurantDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RestaurantDTO>> GetRestaurantById(
        int id,
        CancellationToken cancellationToken)
    {
        var restaurant = await restaurantServices.GetByIdAsync(id, cancellationToken);
        if (restaurant is null)
        {
            return NotFound(new Error("RestaurantNotFound", $"Restaurant with ID {id} was not found.", 404));
        }

        return Ok(restaurant);
    }

    /// <summary>
    /// Returns the menu items offered by a specific restaurant.
    /// </summary>
    [HttpGet("{id:int}/menu")]
    [ProducesResponseType(typeof(List<MenuItemDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<MenuItemDTO>>> GetRestaurantMenu(
        int id,
        CancellationToken cancellationToken)
    {
        var menu = await restaurantServices.GetMenuAsync(id, cancellationToken);
        if (menu is null)
        {
            return NotFound(new Error("RestaurantNotFound", $"Restaurant with ID {id} was not found.", 404));
        }

        return Ok(menu);
    }

    /// <summary>
    /// Creates a restaurant. Requires the Admin role.
    /// </summary>
    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    [ProducesResponseType(typeof(RestaurantDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RestaurantDTO>> CreateRestaurant(
        [FromBody] CreateRestaurantDTO request,
        CancellationToken cancellationToken)
    {
        var result = await restaurantServices.CreateAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return CreatedAtAction(nameof(GetRestaurantById), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>
    /// Replaces a restaurant. Requires the Admin role.
    /// </summary>
    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(RestaurantDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RestaurantDTO>> UpdateRestaurant(
        int id,
        [FromBody] UpdateRestaurantDTO request,
        CancellationToken cancellationToken)
    {
        var result = await restaurantServices.UpdateAsync(id, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Soft-deletes a restaurant and its menu items. Requires the Admin role.
    /// </summary>
    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRestaurant(int id, CancellationToken cancellationToken)
    {
        var result = await restaurantServices.DeleteAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return NoContent();
    }
}
