namespace AddsEats.Api.Services.FileServices;

public class FileStorage : IFileStorage
{
    private readonly string _uploadFolder;
    
    public FileStorage(IWebHostEnvironment env)
    {
        _uploadFolder = Path.Combine(env.ContentRootPath, "uploads");
        Directory.CreateDirectory(_uploadFolder);
    }

    public async Task SaveAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        var fullPath = Path.Combine(_uploadFolder, fileName);
        await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);
        await content.CopyToAsync(stream, cancellationToken);
    }

    public async Task<Stream?> OpenAsync(string fileName, CancellationToken cancellationToken)
    {
        var fullPath = Path.Combine(_uploadFolder, fileName);
        if (!File.Exists(fullPath))
        {
            return null;
        } 
        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 8192, true);
        return stream;
    }
}