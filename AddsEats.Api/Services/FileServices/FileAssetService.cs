using AddsEats.Api.Common;
using AddsEats.Api.Data;
using AddsEats.Api.DTOs;
using AddsEats.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AddsEats.Api.Services.FileServices;

/// <summary>
/// Stores upload metadata in the database and keeps it in sync with the file store.
/// </summary>
public class FileAssetService(AppDbContext context, IFileStorage fileStorage)
{
    public async Task<FileMetadataDTO> SaveAsync(
        Stream content,
        string fileName,
        string originalFileName,
        string contentType,
        long sizeBytes,
        int ownerId,
        CancellationToken cancellationToken = default)
    {
        await fileStorage.SaveAsync(content, fileName, cancellationToken);

        var asset = new FileAsset
        {
            FileName = fileName,
            OriginalFileName = originalFileName,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            OwnerId = ownerId,
            CreatedAtUtc = DateTime.UtcNow
        };

        context.FileAssets.Add(asset);
        await context.SaveChangesAsync(cancellationToken);

        return ToDto(asset);
    }

    public async Task<FileMetadataDTO?> GetByFileNameAsync(
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var asset = await context.FileAssets
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.FileName == fileName, cancellationToken);

        return asset is null ? null : ToDto(asset);
    }

    public async Task<PaginatedResult<FileMetadataDTO>> GetForOwnerAsync(
        int ownerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var files = context.FileAssets.AsNoTracking().Where(f => f.OwnerId == ownerId);
        var totalCount = await files.CountAsync(cancellationToken);

        var items = await files
            .OrderByDescending(f => f.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new FileMetadataDTO(
                f.Id,
                f.FileName,
                f.OriginalFileName,
                f.ContentType,
                f.SizeBytes,
                f.OwnerId,
                f.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PaginatedResult<FileMetadataDTO>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Result<bool>> DeleteAsync(
        string fileName,
        int requesterId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var asset = await context.FileAssets
            .FirstOrDefaultAsync(f => f.FileName == fileName, cancellationToken);

        if (asset is null)
        {
            return Result<bool>.Failure("FileNotFound", $"File '{fileName}' was not found.", 404);
        }

        if (!isAdmin && asset.OwnerId != requesterId)
        {
            return Result<bool>.Failure("Forbidden", "You can only delete your own files.", 403);
        }

        await fileStorage.DeleteAsync(fileName, cancellationToken);
        context.FileAssets.Remove(asset);
        await context.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }

    private static FileMetadataDTO ToDto(FileAsset asset) =>
        new(
            asset.Id,
            asset.FileName,
            asset.OriginalFileName,
            asset.ContentType,
            asset.SizeBytes,
            asset.OwnerId,
            asset.CreatedAtUtc);
}
