namespace AddsEats.Api.Models;

/// <summary>
/// Metadata for a file stored by the local file storage implementation.
/// </summary>
public class FileAsset
{
    public int Id { get; set; }

    /// <summary>
    /// Bare stored file name (GUID + extension).
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public int OwnerId { get; set; }

    public User Owner { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
