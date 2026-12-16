namespace WearDiary.Application.Abstractions.Storage;

public sealed record StoredMediaObject(Stream Content, string ContentType);

public sealed record ProcessedImageResult(
    byte[] SanitizedFullImage,
    byte[] ThumbnailImage,
    string ContentType,
    int Width,
    int Height);

public interface IMediaStorageService
{
    Task<bool> IsHealthyAsync(CancellationToken cancellationToken);

    Task UploadPrivateAsync(
        string storageKey,
        byte[] content,
        string contentType,
        CancellationToken cancellationToken);

    Task<StoredMediaObject?> OpenReadPrivateAsync(
        string storageKey,
        CancellationToken cancellationToken);

    Task DeleteIfExistsAsync(
        string storageKey,
        CancellationToken cancellationToken);
}

public interface IImageSanitizerService
{
    Task<ProcessedImageResult> SanitizeAvatarAsync(
        Stream inputStream,
        string declaredContentType,
        long contentLength,
        CancellationToken cancellationToken);
}
