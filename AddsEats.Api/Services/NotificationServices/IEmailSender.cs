namespace AddsEats.Api.Services.NotificationServices;

/// <summary>
/// Transport seam for outgoing email. Implementations own delivery; callers only
/// supply an already-rendered <see cref="Models.EmailMessage"/>.
/// </summary>
public interface IEmailSender
{
    /// <summary>
    /// Delivers the message and returns an identifier for the delivery
    /// (a draft file name for the development sender).
    /// </summary>
    Task<string> SendEmailAsync(Models.EmailMessage message, CancellationToken cancellationToken);
}
