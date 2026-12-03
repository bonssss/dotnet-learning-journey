using System.Globalization;
using AddsEats.Api.DTOs;

namespace AddsEats.Api.Services.NotificationServices;

/// <summary>
/// Builds the order-confirmation message from order details, renders the
/// <c>order-confirmed.en</c> templates, and hands the result to <see cref="IEmailSender"/>.
/// </summary>
public class OrderConfirmationEmailService
{
    private const string TemplateName = "order-confirmed.en";

    private readonly IEmailSender _emailSender;
    private readonly EmailTemplateRenderer _renderer;

    public OrderConfirmationEmailService(IEmailSender emailSender, EmailTemplateRenderer renderer)
    {
        _emailSender = emailSender;
        _renderer = renderer;
    }

    /// <returns>The identifier of the sent message (the draft file name for the development sender).</returns>
    public async Task<string> SendOrderConfirmationAsync(OrderConfirmationEmailDTO request, CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, string>
        {
            ["CustomerName"] = request.CustomerName,
            ["OrderId"] = request.OrderId.ToString(CultureInfo.InvariantCulture),
            ["TotalAmount"] = request.TotalAmount.ToString("N2", CultureInfo.InvariantCulture) + " ETB",
        };

        var plainBody = await _renderer.RenderPlainAsync(TemplateName, values, cancellationToken);
        var htmlBody = await _renderer.RenderHtmlAsync(TemplateName, values, cancellationToken);

        var message = new Models.EmailMessage(
            request.To,
            $"Order #{request.OrderId} confirmed",
            plainBody,
            htmlBody);

        return await _emailSender.SendEmailAsync(message, cancellationToken);
    }
}
