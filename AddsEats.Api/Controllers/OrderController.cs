using System.Security.Claims;
using AddsEats.Api.Authorization;
using AddsEats.Api.Common;
using AddsEats.Api.Constants;
using AddsEats.Api.DTOs;
using AddsEats.Api.Services.OrderServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddsEats.Api.Controllers;

/// <summary>
/// Place orders, list your orders, and manage the order lifecycle.
/// Totals are always computed on the server.
/// </summary>
[ApiController]
[Authorize]
[Route("api/orders")]
[Produces("application/json")]
public class OrderController(
    IOrderServices orderService,
    IAuthorizationService authorizationService) : ControllerBase
{
    /// <summary>
    /// Returns the caller's orders. Administrators see every order.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResult<OrderDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResult<OrderDTO>>> GetOrders(
        [FromQuery] OrderQuery query,
        CancellationToken cancellationToken)
    {
        var customerId = User.IsInRole(Roles.Admin) ? null : GetCurrentUserId();
        if (!User.IsInRole(Roles.Admin) && customerId is null)
        {
            return Unauthorized(new Error("Unauthorized", "A valid user token is required.", 401));
        }

        return Ok(await orderService.GetOrdersAsync(query, customerId, cancellationToken));
    }

    /// <summary>
    /// Returns a previously placed order. Customers may only read their own orders.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDTO>> GetOrderById(int id, CancellationToken cancellationToken)
    {
        var order = await orderService.GetEntityAsync(id, cancellationToken);
        if (order is null)
        {
            return NotFound(new Error("OrderNotFound", $"Order with ID {id} was not found.", 404));
        }

        var authorization = await authorizationService.AuthorizeAsync(User, order, OrderOperation.Read);
        if (!authorization.Succeeded)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new Error(
                "Forbidden",
                "You can only read your own orders.",
                403));
        }

        var dto = await orderService.GetByIdAsync(id, cancellationToken);
        return Ok(dto);
    }

    /// <summary>
    /// Places a new order after validating the restaurant and every menu item.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDTO>> CreateOrder(
        [FromBody] CreateOrderDTO request,
        CancellationToken cancellationToken)
    {
        var customerId = GetCurrentUserId();
        if (customerId is null)
        {
            return Unauthorized(new Error("Unauthorized", "A valid user token is required.", 401));
        }

        var result = await orderService.CreateOrderAsync(request, customerId.Value, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return CreatedAtAction(nameof(GetOrderById), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>
    /// Moves an order to a new lifecycle status. Requires the Admin role.
    /// </summary>
    [Authorize(Roles = Roles.Admin)]
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(OrderDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDTO>> UpdateOrderStatus(
        int id,
        [FromBody] UpdateOrderStatusDTO request,
        CancellationToken cancellationToken)
    {
        if (request.Status is null)
        {
            return BadRequest(new Error("ValidationFailed", "Status is required.", 400));
        }

        var result = await orderService.UpdateStatusAsync(id, request.Status.Value, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Cancels one of the caller's orders while it is still cancellable.
    /// </summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(OrderDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDTO>> CancelOrder(int id, CancellationToken cancellationToken)
    {
        var order = await orderService.GetEntityAsync(id, cancellationToken);
        if (order is null)
        {
            return NotFound(new Error("OrderNotFound", $"Order with ID {id} was not found.", 404));
        }

        var authorization = await authorizationService.AuthorizeAsync(User, order, OrderOperation.Update);
        if (!authorization.Succeeded)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new Error(
                "Forbidden",
                "You can only cancel your own orders.",
                403));
        }

        var result = await orderService.CancelAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return int.TryParse(value, out var id) ? id : null;
    }
}
