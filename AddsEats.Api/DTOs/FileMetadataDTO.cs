namespace AddsEats.Api.DTOs;

/// <summary>
/// Metadata for an uploaded file.
/// </summary>
public record FileMetadataDTO(
    int Id,
    string FileName,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    int OwnerId,
    DateTime CreatedAtUtc);
