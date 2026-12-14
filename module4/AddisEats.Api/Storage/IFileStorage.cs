namespace AddisEats.Api.Storage;

public interface IFileStorage
{
    Task SaveAsync(Stream content, string storedName, CancellationToken cancellationToken);
    Task<Stream?> OpenAsync(string storedName, CancellationToken cancellationToken);
    Task DeleteAsync(string storedName, CancellationToken cancellationToken);
    Task<IReadOnlyList<StoredFileInfo>> ListStoredFilesAsync(CancellationToken cancellationToken);
}
