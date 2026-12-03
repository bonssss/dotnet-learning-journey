using AddsEats.Api.Services.FileServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using AddsEats.Api.DTOs;
using System.IO;
using System.Linq;


namespace AddsEats.Api.Controllers;

[ApiController]
[Route("api/files")]
public class FileController : ControllerBase
{
    private readonly IFileStorage _fileStorage;

    public FileController(IFileStorage fileStorage)
    {
        _fileStorage = fileStorage;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024)]

    public async Task<ActionResult<UploadFileResponseDTO>> UploadFile(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded");
        if (file.Length > 10 * 1024 * 1024)
            return BadRequest("File size exceeds the limit of 10MB");
        var extension = Path.GetExtension(file.FileName).ToLower();
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        if (!allowedExtensions.Contains(extension))
            return BadRequest("only these extensions are allowed: " + string.Join(", ", allowedExtensions));
        var allowedContentTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
        if (!allowedContentTypes.Contains(file.ContentType))
            return BadRequest("Invalid file type");

        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var bytesRead = await stream.ReadAsync(header.AsMemory(), cancellationToken);

        var isValidImage = extension switch {
            ".jpg" => header[..3].SequenceEqual(new byte[] { 0xFF, 0xD8, 0xFF }),
            ".jpeg" => header[..3].SequenceEqual(new byte[] { 0xFF, 0xD8, 0xFF }),
            ".png" => header.Take(4).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 }),
            ".gif" => header[..4].SequenceEqual(new byte[] { 0x47, 0x49, 0x46, 0x38 }),
            ".webp" => header[..4].SequenceEqual(new byte[] { 0x52, 0x49, 0x46, 0x46 }) && header[8..12].SequenceEqual(new byte[] { 0x57, 0x45, 0x42, 0x50 }),
            _ => false
        };
        
        if (!isValidImage)
            return BadRequest("Invalid image file");  

        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        stream.Position = 0;

        await _fileStorage.SaveAsync(stream, storedFileName, cancellationToken);
        var response
         = new UploadFileResponseDTO{
            FileName =storedFileName
         };
         return CreatedAtAction(nameof(GetFile),new {fileName=storedFileName}, response);
    }

    [Authorize]
    [HttpGet("{fileName}")]
    public async Task<ActionResult> GetFile(string fileName,CancellationToken cancellationToken){

        var extension = Path.GetExtension(fileName).ToLower();
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        if (!allowedExtensions.Contains(extension))
            return BadRequest("Invalid file type");

        var stream = await _fileStorage.OpenAsync(fileName,cancellationToken);
        if(stream == null)
            return NotFound();
        var contentType = extension switch
        {
            ".jpg"=>"image/jpeg",
            ".jpeg"=>"image/jpeg",
            ".png"=>"image/png",
            ".gif"=>"image/gif",
            ".webp"=>"image/webp",
            _=>"application/octet-stream",

        };
        
        Response.Headers.CacheControl = "public, max-age=31536000";
        return File(stream, contentType);
        
    }
}