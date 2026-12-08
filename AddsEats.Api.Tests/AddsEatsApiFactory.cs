using System.Collections.Concurrent;
using AddsEats.Api.Models;
using AddsEats.Api.Services.FileServices;
using AddsEats.Api.Services.NotificationServices;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AddsEats.Api.Tests;

/// <summary>
/// Boots the real API with an isolated SQLite database, fixed test secrets, and
/// an in-memory file store. Each factory instance owns its own database file.
/// </summary>
public sealed class AddsEatsApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(
        Path.GetTempPath(),
        $"addseats-tests-{Guid.NewGuid():N}.db");

    public AddsEatsApiFactory()
    {
        // Program.cs reads these values before WebApplicationFactory's
        // ConfigureAppConfiguration callbacks run, so they must be in the
        // process environment when the host entry point executes.
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_dbPath}");
        Environment.SetEnvironmentVariable("Jwt__SigningKey", "integration-test-signing-key-at-least-32-bytes");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "addiseats-tests");
        Environment.SetEnvironmentVariable("Jwt__Audience", "addiseats-tests");
        Environment.SetEnvironmentVariable("Admin__ApiKey", "test-admin-key");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = $"Data Source={_dbPath}",
                ["Jwt:SigningKey"] = "integration-test-signing-key-at-least-32-bytes",
                ["Jwt:Issuer"] = "addiseats-tests",
                ["Jwt:Audience"] = "addiseats-tests",
                ["Admin:ApiKey"] = "test-admin-key"
            });
        });

        builder.ConfigureServices(services =>
        {
            // Keep uploads out of the working tree and out of the real uploads folder.
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage, InMemoryFileStorage>();

            // Do not write .eml files into the repository's outbox during tests.
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender, RecordingEmailSender>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        foreach (var suffix in new[] { string.Empty, "-shm", "-wal" })
        {
            try
            {
                File.Delete(_dbPath + suffix);
            }
            catch (IOException)
            {
                // Best-effort cleanup only.
            }
        }
    }
}

/// <summary>
/// Dictionary-backed file store so tests never touch the repository's uploads folder.
/// </summary>
public sealed class InMemoryFileStorage : IFileStorage
{
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);

    public async Task SaveAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        _files[fileName] = buffer.ToArray();
    }

    public Task<Stream?> OpenAsync(string fileName, CancellationToken cancellationToken)
    {
        if (!_files.TryGetValue(fileName, out var bytes))
        {
            return Task.FromResult<Stream?>(null);
        }

        return Task.FromResult<Stream?>(new MemoryStream(bytes, writable: false));
    }

    public Task<bool> DeleteAsync(string fileName, CancellationToken cancellationToken)
    {
        return Task.FromResult(_files.Remove(fileName));
    }
}

/// <summary>
/// Captures rendered messages in memory instead of writing them to the outbox folder.
/// </summary>
public sealed class RecordingEmailSender : IEmailSender
{
    public ConcurrentQueue<EmailMessage> Messages { get; } = new();

    public Task<string> SendEmailAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        Messages.Enqueue(message);
        return Task.FromResult($"test-message-{Messages.Count}");
    }
}
