using AddsEats.Api.Common;
using AddsEats.Api.Constants;
using AddsEats.Api.DTOs;
using AddsEats.Api.Services.MenuItemServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddsEats.Api.Controllers;

/// <summary>
/// Browse the menu catalog and manage menu items (Admin).
/// </summary>
[ApiController]
[Authorize]
[Route("api/menuitems")]
[Produces("application/json")]
public class MenuItemController(IMenuItemServices menuItemServices) : ControllerBase
{
    /// <summary>
    /// Returns a paginated, filterable list of menu items.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResult<MenuItemDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResult<MenuItemDTO>>> GetMenuItems(
        [FromQuery] MenuItemQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await menuItemServices.GetAllAsync(query, cancellationToken));
    }

    /// <summary>
    /// Returns a single menu item by its id.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MenuItemDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MenuItemDTO>> GetMenuItemById(
        int id,
        CancellationToken cancellationToken)
    {
        var menuItem = await menuItemServices.GetByIdAsync(id, cancellationToken);
        if (menuItem is null)
        {
            return NotFound(new Error("MenuItemNotFound", $"Menu item with ID {id} was not found.", 404));
        }

        return Ok(menuItem);
    }

    /// <summary>
    /// Creates a menu item for a restaurant. Requires the Admin role.
    /// </summary>
    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    [ProducesResponseType(typeof(MenuItemDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MenuItemDTO>> CreateMenuItem(
        [FromBody] CreateMenuItemDTO request,
        CancellationToken cancellationToken)
    {
        var result = await menuItemServices.CreateAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return CreatedAtAction(nameof(GetMenuItemById), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>
    /// Replaces a menu item. Requires the Admin role.
    /// </summary>
    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(MenuItemDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MenuItemDTO>> UpdateMenuItem(
        int id,
        [FromBody] UpdateMenuItemDTO request,
        CancellationToken cancellationToken)
    {
        var result = await menuItemServices.UpdateAsync(id, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Soft-deletes a menu item. Requires the Admin role.
    /// </summary>
    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMenuItem(int id, CancellationToken cancellationToken)
    {
        var result = await menuItemServices.DeleteAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return NoContent();
    }
}
