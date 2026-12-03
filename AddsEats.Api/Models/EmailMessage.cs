namespace AddsEats.Api.Models;

/// <summary>
/// A fully rendered message handed to an <see cref="Services.NotificationServices.IEmailSender"/>.
/// </summary>
/// <param name="To">Recipient address.</param>
/// <param name="Subject">Subject line; must not contain line breaks.</param>
/// <param name="PlainBody">Plain-text fallback body.</param>
/// <param name="HtmlBody">HTML body.</param>
public record EmailMessage(
    string To,
    string Subject,
    string PlainBody,
    string HtmlBody
);
