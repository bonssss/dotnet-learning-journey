using System.Globalization;
using System.Text;
using AddsEats.Api.Models;

namespace AddsEats.Api.Services.NotificationServices;

/// <summary>
/// Development sender: writes a valid <c>.eml</c> file to the outbox folder
/// instead of contacting an SMTP server. Swap the <see cref="IEmailSender"/>
/// registration for a real transport in production.
/// </summary>
public class EmailSender : IEmailSender
{
    private readonly string _outboxFolder;

    public EmailSender(IWebHostEnvironment env)
    {
        _outboxFolder = Path.Combine(env.ContentRootPath, "outbox");
        Directory.CreateDirectory(_outboxFolder);
    }

    public async Task<string> SendEmailAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var fileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss}-{Guid.NewGuid():N}.eml";
        var filePath = Path.Combine(_outboxFolder, fileName);

        const string crlf = "\r\n";
        var boundary = "----=_AddsEats_" + Guid.NewGuid().ToString("N");

        var emailContent = string.Join(
            crlf,
            "Date: " + DateTime.UtcNow.ToString("r", CultureInfo.InvariantCulture),
            "From: no-reply@addseats.local",
            "To: " + SanitizeHeader(message.To),
            "Subject: " + SanitizeHeader(message.Subject),
            "MIME-Version: 1.0",
            "Content-Type: multipart/alternative; boundary=\"" + boundary + "\"",
            "",
            "--" + boundary,
            "Content-Type: text/plain; charset=utf-8",
            "Content-Transfer-Encoding: base64",
            "",
            ToBase64(message.PlainBody),
            "",
            "--" + boundary,
            "Content-Type: text/html; charset=utf-8",
            "Content-Transfer-Encoding: base64",
            "",
            ToBase64(message.HtmlBody),
            "",
            "--" + boundary + "--",
            "");

        // Write raw UTF-8 bytes: Encoding.UTF8 would emit a BOM that corrupts the first header.
        await File.WriteAllBytesAsync(filePath, Encoding.UTF8.GetBytes(emailContent), cancellationToken);
        return fileName;
    }

    /// <summary>Wraps base64 at 76 characters per line, as MIME requires.</summary>
    private static string ToBase64(string value) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(value), Base64FormattingOptions.InsertLineBreaks);

    /// <summary>
    /// Strips CR/LF so a crafted recipient or subject cannot inject extra headers.
    /// </summary>
    private static string SanitizeHeader(string value) =>
        value.Replace("\r", string.Empty).Replace("\n", string.Empty).Trim();
}
