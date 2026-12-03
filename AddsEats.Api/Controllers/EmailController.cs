using AddsEats.Api.DTOs;
using AddsEats.Api.Services.NotificationServices;
using Microsoft.AspNetCore.Mvc;

namespace AddsEats.Api.Controllers;

[ApiController]
[Route("api/email")]
public class EmailController : ControllerBase
{
    private readonly OrderConfirmationEmailService _emailService;

    public EmailController(OrderConfirmationEmailService emailService)
    {
        _emailService = emailService;
    }

    /// <summary>
    /// Renders the order-confirmation templates and sends them through the configured
    /// <see cref="IEmailSender"/>. Requires an authenticated caller (default fallback policy).
    /// </summary>
    [HttpPost("order-confirmation")]
    public async Task<ActionResult<EmailDraftResponseDTO>> SendOrderConfirmationAsync(
        [FromBody] OrderConfirmationEmailDTO request,
        CancellationToken cancellationToken)
    {
        var fileName = await _emailService.SendOrderConfirmationAsync(request, cancellationToken);
        return Ok(new EmailDraftResponseDTO(fileName));
    }
}
