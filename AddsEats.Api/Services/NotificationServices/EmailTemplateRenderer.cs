using System.Net;

namespace AddsEats.Api.Services.NotificationServices;

/// <summary>
/// Loads email templates from <c>EmailTemplates/</c> and fills their <c>[[Placeholder]]</c> slots.
/// </summary>
public class EmailTemplateRenderer
{
    private readonly IWebHostEnvironment _env;

    public EmailTemplateRenderer(IWebHostEnvironment env)
    {
        _env = env;
    }

    /// <summary>
    /// Renders the HTML variant. Values are HTML-encoded so user-supplied text cannot inject markup.
    /// </summary>
    public async Task<string> RenderHtmlAsync(string templateName, Dictionary<string, string> values, CancellationToken cancellationToken)
    {
        var template = await File.ReadAllTextAsync(ResolvePath(templateName, "html"), cancellationToken);

        foreach (var (key, value) in values)
        {
            template = template.Replace("[[" + key + "]]", WebUtility.HtmlEncode(value), StringComparison.Ordinal);
        }

        return template;
    }

    /// <summary>
    /// Renders the plain-text variant. Values are inserted verbatim, since there is no markup to escape.
    /// </summary>
    public async Task<string> RenderPlainAsync(string templateName, Dictionary<string, string> values, CancellationToken cancellationToken)
    {
        var template = await File.ReadAllTextAsync(ResolvePath(templateName, "txt"), cancellationToken);

        foreach (var (key, value) in values)
        {
            template = template.Replace("[[" + key + "]]", value, StringComparison.Ordinal);
        }

        return template;
    }

    private string ResolvePath(string templateName, string extension)
    {
        var templatesRoot = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "EmailTemplates"));
        var fullPath = Path.GetFullPath(Path.Combine(templatesRoot, $"{templateName}.{extension}"));

        if (!fullPath.StartsWith(templatesRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new ArgumentException($"Invalid template name '{templateName}'.", nameof(templateName));

        return fullPath;
    }
}
