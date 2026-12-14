namespace AddisEats.Api.Storage;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootDirectory;

    public LocalFileStorage(IWebHostEnvironment environment)
    {
        _rootDirectory = Path.GetFullPath(
            Path.Combine(environment.ContentRootPath, "..", "AddisEats.Api.Uploads"));
    }

    public async Task SaveAsync(Stream content, string storedName, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_rootDirectory);
        string destination = GetPath(storedName);
        string temporaryName = $"{Guid.NewGuid():N}.tmp";
        string temporaryPath = GetPath(temporaryName);
        bool moved = false;

        try
        {
            await using (var output = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await content.CopyToAsync(output, cancellationToken);
            }

            File.Move(temporaryPath, destination);
            moved = true;
        }
        finally
        {
            if (!moved && File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public Task<Stream?> OpenAsync(string storedName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string path = GetPath(storedName);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 81920, FileOptions.Asynchronous | FileOptions.SequentialScan)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storedName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        File.Delete(GetPath(storedName));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<StoredFileInfo>> ListStoredFilesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Directory.Exists(_rootDirectory))
            return Task.FromResult<IReadOnlyList<StoredFileInfo>>([]);

        var files = new List<StoredFileInfo>();
        foreach (string path in Directory.EnumerateFiles(_rootDirectory, "*", SearchOption.TopDirectoryOnly))
        {
            cancellationToken.ThrowIfCancellationRequested();
            string name = Path.GetFileName(path);
            if (!IsStoredName(name))
                continue;

            files.Add(new StoredFileInfo(name, File.GetLastWriteTimeUtc(path)));
        }

        return Task.FromResult<IReadOnlyList<StoredFileInfo>>(files);
    }

    private string GetPath(string storedName)
    {
        string extension = Path.GetExtension(storedName);
        string fileStem = Path.GetFileNameWithoutExtension(storedName);
        if (!Guid.TryParseExact(fileStem, "N", out _)
            || extension is not (".jpg" or ".jpeg" or ".png" or ".webp" or ".tmp"))
        {
            throw new InvalidOperationException("The stored file name is invalid.");
        }

        string fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, storedName));
        string rootWithSeparator = _rootDirectory + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The stored file path is invalid.");

        return fullPath;
    }

    private static bool IsStoredName(string storedName)
    {
        string extension = Path.GetExtension(storedName);
        string fileStem = Path.GetFileNameWithoutExtension(storedName);
        return Guid.TryParseExact(fileStem, "N", out _)
            && extension is ".jpg" or ".jpeg" or ".png" or ".webp" or ".tmp";
    }
}
