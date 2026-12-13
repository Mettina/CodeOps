using AddisEats.Api.Common;
using AddisEats.Api.Errors;
using AddisEats.Api.Models;
using AddisEats.Api.Storage;
using AddisEats.Api.Validation;

namespace AddisEats.Api.Services;

public sealed class PhotoService : IPhotoService
{
    public const long MaxFileBytes = 5 * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, string> ContentTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp"
        };

    private readonly IFileStorage _storage;

    public PhotoService(IFileStorage storage) => _storage = storage;

    public async Task<Result<PhotoMetadata>> SaveAsync(
        Stream content,
        long length,
        string originalName,
        string declaredContentType,
        CancellationToken cancellationToken)
    {
        if (length == 0)
            return Result<PhotoMetadata>.Fail(
                ErrorCodes.FileEmpty, "The file is empty.", StatusCodes.Status400BadRequest);

        if (length > MaxFileBytes)
            return Result<PhotoMetadata>.Fail(
                ErrorCodes.FileTooLarge, "Maximum file size is 5 MB.", StatusCodes.Status413PayloadTooLarge);

        string extension = Path.GetExtension(originalName.Replace('\\', '/')).ToLowerInvariant();
        if (!ContentTypes.TryGetValue(extension, out string? expectedContentType))
            return Result<PhotoMetadata>.Fail(
                ErrorCodes.FileTypeNotAllowed,
                "Only JPEG, PNG and WebP images are accepted.",
                StatusCodes.Status400BadRequest);

        string mediaType = declaredContentType.Split(';', 2)[0].Trim();
        if (!expectedContentType.Equals(mediaType, StringComparison.OrdinalIgnoreCase))
            return Result<PhotoMetadata>.Fail(
                ErrorCodes.FileContentTypeInvalid,
                "The declared content type does not match the file extension.",
                StatusCodes.Status400BadRequest);

        int requiredHeaderLength = FileSignature.RequiredLength(extension);
        if (length < requiredHeaderLength)
            return Result<PhotoMetadata>.Fail(
                ErrorCodes.FileSignatureInvalid,
                "The file contents do not match an accepted image format.",
                StatusCodes.Status400BadRequest);

        byte[] header = new byte[requiredHeaderLength];
        content.Position = 0;
        await content.ReadExactlyAsync(header, cancellationToken);
        content.Position = 0;

        if (!FileSignature.Matches(header, extension))
            return Result<PhotoMetadata>.Fail(
                ErrorCodes.FileSignatureInvalid,
                "The file contents do not match an accepted image format.",
                StatusCodes.Status400BadRequest);

        string storedName = $"{Guid.NewGuid():N}{extension}";
        await _storage.SaveAsync(content, storedName, cancellationToken);

        string displayName = Path.GetFileName(originalName.Replace('\\', '/'));
        displayName = new string(displayName.Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (displayName.Length > 255)
            displayName = displayName[..255];
        if (string.IsNullOrWhiteSpace(displayName))
            displayName = "photo" + extension;

        return Result<PhotoMetadata>.Ok(new PhotoMetadata(storedName, displayName, expectedContentType));
    }

    public Task<Stream?> OpenAsync(PhotoMetadata photo, CancellationToken cancellationToken)
        => _storage.OpenAsync(photo.StoredName, cancellationToken);

    public Task DeleteAsync(PhotoMetadata photo, CancellationToken cancellationToken)
        => _storage.DeleteAsync(photo.StoredName, cancellationToken);
}
