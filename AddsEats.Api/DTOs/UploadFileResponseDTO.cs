namespace AddsEats.Api.DTOs;

/// <summary>
/// Returned after a successful upload.
/// </summary>
public record UploadFileResponseDTO(
    int Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Url);
