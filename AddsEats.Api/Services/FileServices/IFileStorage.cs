namespace AddsEats.Api.Services.FileServices;


public interface IFileStorage
{
    Task SaveAsync(Stream content, string fileName, CancellationToken cancellationToken);

    Task<Stream?> OpenAsync(string fileName, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(string fileName, CancellationToken cancellationToken);
}
