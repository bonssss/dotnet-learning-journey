using System.Globalization;
using AddsEats.Api.Models;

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

    /// <summary>
    /// Sends a confirmation for an existing order. The recipient is resolved by the
    /// caller from the authenticated customer, never from request body data.
    /// </summary>
    /// <returns>The identifier of the sent message (the draft file name for the development sender).</returns>
    public async Task<string> SendOrderConfirmationAsync(
        Order order,
        string to,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (string.IsNullOrWhiteSpace(to))
        {
            throw new ArgumentException("A recipient email address is required.", nameof(to));
        }

        var values = new Dictionary<string, string>
        {
            ["CustomerName"] = order.CustomerName,
            ["OrderId"] = order.Id.ToString(CultureInfo.InvariantCulture),
            ["TotalAmount"] = order.TotalAmount.ToString("N2", CultureInfo.InvariantCulture) + " ETB",
        };

        var plainBody = await _renderer.RenderPlainAsync(TemplateName, values, cancellationToken);
        var htmlBody = await _renderer.RenderHtmlAsync(TemplateName, values, cancellationToken);

        var message = new EmailMessage(
            to,
            $"Order #{order.Id} confirmed",
            plainBody,
            htmlBody);

        return await _emailSender.SendEmailAsync(message, cancellationToken);
    }
}
