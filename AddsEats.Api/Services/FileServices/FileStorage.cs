namespace AddsEats.Api.Services.FileServices;

public class FileStorage : IFileStorage
{
    private readonly string _uploadFolder;
    
    public FileStorage(IWebHostEnvironment env)
    {
        _uploadFolder = Path.GetFullPath(Path.Combine(env.ContentRootPath, "uploads"));
        Directory.CreateDirectory(_uploadFolder);
    }

    public async Task SaveAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        var fullPath = ResolvePath(fileName);
        await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);
        await content.CopyToAsync(stream, cancellationToken);
    }

    public Task<Stream?> OpenAsync(string fileName, CancellationToken cancellationToken)
    {
        var fullPath = ResolvePath(fileName);
        if (!File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 8192, true);
        return Task.FromResult<Stream?>(stream);
    }

    public Task<bool> DeleteAsync(string fileName, CancellationToken cancellationToken)
    {
        var fullPath = ResolvePath(fileName);
        if (!File.Exists(fullPath))
        {
            return Task.FromResult(false);
        }

        File.Delete(fullPath);
        return Task.FromResult(true);
    }

    /// <summary>
    /// Resolves a stored file name inside the uploads root and rejects any path
    /// that would escape it. This protects the storage layer even if a caller
    /// forgets to validate the name.
    /// </summary>
    private string ResolvePath(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("A file name is required.", nameof(fileName));
        }

        var root = _uploadFolder.EndsWith(Path.DirectorySeparatorChar)
            ? _uploadFolder
            : _uploadFolder + Path.DirectorySeparatorChar;

        var fullPath = Path.GetFullPath(Path.Combine(_uploadFolder, fileName));
        if (!fullPath.StartsWith(root, StringComparison.Ordinal))
        {
            throw new ArgumentException("The file name resolves outside the uploads folder.", nameof(fileName));
        }

        return fullPath;
    }
}
