using AddisEats.Api.Data;
using AddisEats.Api.Storage;

namespace AddisEats.Api.Jobs;

public sealed class OrphanedFileSweepHandler
{
    private static readonly TimeSpan MinimumFileAge = TimeSpan.FromHours(1);
    private readonly IFileStorage _storage;
    private readonly InMemoryDb _database;
    private readonly OrderStore _orders;
    private readonly ILogger<OrphanedFileSweepHandler> _log;

    public OrphanedFileSweepHandler(
        IFileStorage storage,
        InMemoryDb database,
        OrderStore orders,
        ILogger<OrphanedFileSweepHandler> log)
    {
        _storage = storage;
        _database = database;
        _orders = orders;
        _log = log;
    }

    public async Task<int> SweepAsync(CancellationToken ct)
    {
        var referencedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var menuItem in _database.MenuItems)
        {
            if (menuItem.Photo is not null)
                referencedNames.Add(menuItem.Photo.StoredName);
        }

        foreach (var order in _orders.Snapshot())
        {
            if (order.ConfirmationPhoto is not null)
                referencedNames.Add(order.ConfirmationPhoto.StoredName);
        }

        IReadOnlyList<StoredFileInfo> files = await _storage.ListStoredFilesAsync(ct);
        DateTime cutoffUtc = DateTime.UtcNow - MinimumFileAge;
        int deleted = 0;

        foreach (StoredFileInfo file in files)
        {
            ct.ThrowIfCancellationRequested();
            if (file.LastModifiedUtc > cutoffUtc || referencedNames.Contains(file.Name))
                continue;

            try
            {
                await _storage.DeleteAsync(file.Name, ct);
                deleted++;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (IOException exception)
            {
                _log.LogWarning(
                    "Could not remove stale upload {StoredName}: {ErrorType}",
                    file.Name,
                    exception.GetType().Name);
            }
            catch (UnauthorizedAccessException exception)
            {
                _log.LogWarning(
                    "Could not remove stale upload {StoredName}: {ErrorType}",
                    file.Name,
                    exception.GetType().Name);
            }
        }

        _log.LogInformation(
            "Orphaned upload sweep examined {FileCount} files and removed {DeletedCount}",
            files.Count,
            deleted);
        return deleted;
    }
}
