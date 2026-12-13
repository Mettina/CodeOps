using AddisEats.Api.Common;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IPhotoService
{
    Task<Result<PhotoMetadata>> SaveAsync(
        Stream content,
        long length,
        string originalName,
        string declaredContentType,
        CancellationToken cancellationToken);

    Task<Stream?> OpenAsync(PhotoMetadata photo, CancellationToken cancellationToken);
    Task DeleteAsync(PhotoMetadata photo, CancellationToken cancellationToken);
}
