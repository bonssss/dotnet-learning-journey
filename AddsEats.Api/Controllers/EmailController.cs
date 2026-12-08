using AddsEats.Api.Authorization;
using AddsEats.Api.Common;
using AddsEats.Api.DTOs;
using AddsEats.Api.Services.NotificationServices;
using AddsEats.Api.Services.OrderServices;
using AddsEats.Api.Services.UserServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddsEats.Api.Controllers;

/// <summary>
/// Re-sends notifications for resources owned by the authenticated customer.
/// The recipient and order details are always resolved server-side from the
/// stored order, never from client-supplied body values.
/// </summary>
[ApiController]
[Authorize]
[Route("api/email")]
public class EmailController(
    IOrderServices orderService,
    IAuthorizationService authorizationService,
    UserService userService,
    OrderConfirmationEmailService emailService) : ControllerBase
{
    /// <summary>
    /// Re-sends the confirmation email for one of the caller's own orders.
    /// </summary>
    /// <param name="orderId">Id of the order to resend the confirmation for.</param>
    /// <param name="cancellationToken">Cancels rendering and delivery if the client disconnects.</param>
    /// <response code="200">The confirmation was rendered and handed to the email sender.</response>
    /// <response code="400">The customer has no email address on file.</response>
    /// <response code="403">The caller does not own the order.</response>
    /// <response code="404">No order exists with the given id.</response>
    [HttpPost("orders/{orderId:int}/confirmation")]
    [ProducesResponseType(typeof(EmailDraftResponseDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmailDraftResponseDTO>> ResendOrderConfirmation(
        int orderId,
        CancellationToken cancellationToken)
    {
        var order = await orderService.GetEntityAsync(orderId, cancellationToken);
        if (order is null)
        {
            return NotFound(new Error(
                "OrderNotFound",
                $"Order with ID {orderId} was not found.",
                StatusCodes.Status404NotFound));
        }

        var authorizationResult = await authorizationService.AuthorizeAsync(User, order, OrderOperation.Read);
        if (!authorizationResult.Succeeded)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new Error(
                "Forbidden",
                "You can only resend the confirmation for your own order.",
                StatusCodes.Status403Forbidden));
        }

        var customer = await userService.GetByIdAsync(order.CustomerId, cancellationToken);
        if (customer is null || string.IsNullOrWhiteSpace(customer.Email))
        {
            return BadRequest(new Error(
                "EmailUnavailable",
                "The customer does not have an email address on file.",
                StatusCodes.Status400BadRequest));
        }

        var fileName = await emailService.SendOrderConfirmationAsync(order, customer.Email, cancellationToken);
        return Ok(new EmailDraftResponseDTO(fileName));
    }
}
