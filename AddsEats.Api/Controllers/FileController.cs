using System.Security.Claims;
using AddsEats.Api.Common;
using AddsEats.Api.Constants;
using AddsEats.Api.DTOs;
using AddsEats.Api.Services.FileServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddsEats.Api.Controllers;

/// <summary>
/// Upload, list, fetch, and delete images. Uploads are tracked in the database.
/// </summary>
[ApiController]
[Authorize]
[Route("api/files")]
public class FileController(IFileStorage fileStorage, FileAssetService fileAssets) : ControllerBase
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".gif", ".webp"];

    private static readonly string[] AllowedContentTypes =
        ["image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp"];

    /// <summary>
    /// Uploads an image after checking its extension, content type, and magic bytes.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    [ProducesResponseType(typeof(UploadFileResponseDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UploadFileResponseDTO>> UploadFile(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new Error("NoFile", "No file was uploaded.", 400));
        }

        if (file.Length > 10 * 1024 * 1024)
        {
            return BadRequest(new Error("FileTooLarge", "File size exceeds the 10 MB limit.", 400));
        }

        if (file.Length < 12)
        {
            return BadRequest(new Error("InvalidImage", "The file is too small to be a valid image.", 400));
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return BadRequest(new Error(
                "InvalidFileType",
                $"Only these extensions are allowed: {string.Join(", ", AllowedExtensions)}.",
                400));
        }

        var contentType = file.ContentType.ToLowerInvariant();
        if (!AllowedContentTypes.Contains(contentType))
        {
            return BadRequest(new Error("InvalidContentType", "The file content type is not an allowed image type.", 400));
        }

        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        await stream.ReadExactlyAsync(header, cancellationToken);

        var isValidImage = extension switch
        {
            ".jpg" or ".jpeg" => header[..3].SequenceEqual(new byte[] { 0xFF, 0xD8, 0xFF }),
            ".png" => header[..4].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 }),
            ".gif" => header[..4].SequenceEqual(new byte[] { 0x47, 0x49, 0x46, 0x38 }),
            ".webp" => header[..4].SequenceEqual(new byte[] { 0x52, 0x49, 0x46, 0x46 }) &&
                       header[8..12].SequenceEqual(new byte[] { 0x57, 0x45, 0x42, 0x50 }),
            _ => false
        };

        if (!isValidImage)
        {
            return BadRequest(new Error("InvalidImage", "The file content is not a valid image of the declared type.", 400));
        }

        var ownerId = GetCurrentUserId();
        if (ownerId is null)
        {
            return Unauthorized(new Error("Unauthorized", "A valid user token is required.", 401));
        }

        stream.Position = 0;
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var metadata = await fileAssets.SaveAsync(
            stream,
            storedFileName,
            Path.GetFileName(file.FileName),
            contentType,
            file.Length,
            ownerId.Value,
            cancellationToken);

        var response = new UploadFileResponseDTO(
            metadata.Id,
            metadata.FileName,
            metadata.ContentType,
            metadata.SizeBytes,
            $"/api/files/{metadata.FileName}");

        return CreatedAtAction(nameof(GetFile), new { fileName = metadata.FileName }, response);
    }

    /// <summary>
    /// Lists the caller's uploaded files.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResult<FileMetadataDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResult<FileMetadataDTO>>> GetFiles(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
        {
            return BadRequest(new Error("ValidationFailed", "page must be >= 1 and pageSize must be between 1 and 100.", 400));
        }

        var ownerId = GetCurrentUserId();
        if (ownerId is null)
        {
            return Unauthorized(new Error("Unauthorized", "A valid user token is required.", 401));
        }

        return Ok(await fileAssets.GetForOwnerAsync(ownerId.Value, page, pageSize, cancellationToken));
    }

    /// <summary>
    /// Streams a previously uploaded image by its stored file name.
    /// </summary>
    [HttpGet("{fileName}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetFile(string fileName, CancellationToken cancellationToken)
    {
        if (!IsBareFileName(fileName))
        {
            return BadRequest(new Error("InvalidFileName", "Invalid file name.", 400));
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return BadRequest(new Error("InvalidFileType", "Invalid file type.", 400));
        }

        var metadata = await fileAssets.GetByFileNameAsync(fileName, cancellationToken);
        var stream = await fileStorage.OpenAsync(fileName, cancellationToken);
        if (stream is null)
        {
            return NotFound(new Error("FileNotFound", $"File '{fileName}' was not found.", 404));
        }

        var contentType = metadata?.ContentType ?? extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };

        Response.Headers.CacheControl = "public, max-age=31536000";
        return File(stream, contentType);
    }

    /// <summary>
    /// Deletes one of the caller's files. Administrators may delete any file.
    /// </summary>
    [HttpDelete("{fileName}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteFile(string fileName, CancellationToken cancellationToken)
    {
        if (!IsBareFileName(fileName))
        {
            return BadRequest(new Error("InvalidFileName", "Invalid file name.", 400));
        }

        var ownerId = GetCurrentUserId();
        if (ownerId is null)
        {
            return Unauthorized(new Error("Unauthorized", "A valid user token is required.", 401));
        }

        var result = await fileAssets.DeleteAsync(
            fileName,
            ownerId.Value,
            User.IsInRole(Roles.Admin),
            cancellationToken);

        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return NoContent();
    }

    private static bool IsBareFileName(string fileName) =>
        !string.IsNullOrWhiteSpace(fileName) && Path.GetFileName(fileName) == fileName;

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return int.TryParse(value, out var id) ? id : null;
    }
}
