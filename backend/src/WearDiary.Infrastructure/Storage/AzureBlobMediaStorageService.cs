using Azure.Storage.Blobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WearDiary.Application.Abstractions.Storage;

namespace WearDiary.Infrastructure.Storage;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string ConnectionString { get; set; } = string.Empty;
    public string ContainerName { get; set; } = "weardiary-media-dev";
}

internal sealed class AzureBlobMediaStorageService(
    IOptions<StorageOptions> options,
    ILogger<AzureBlobMediaStorageService> logger) : IMediaStorageService
{
    private BlobContainerClient container => new(options.Value.ConnectionString, options.Value.ContainerName);

    public async Task UploadPrivateAsync(string storageKey, byte[] content, string contentType, CancellationToken cancellationToken)
    {
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        var properties = await container.GetPropertiesAsync(cancellationToken: cancellationToken);
        if (properties.Value.PublicAccess != Azure.Storage.Blobs.Models.PublicAccessType.None)
            throw new InvalidOperationException("Private storage required.");

        await container.GetBlobClient(storageKey).UploadAsync(BinaryData.FromBytes(content),
            new Azure.Storage.Blobs.Models.BlobUploadOptions
            {
                Conditions = new() { IfNoneMatch = Azure.ETag.All },
                HttpHeaders = new() { ContentType = contentType, CacheControl = "private, no-store" }
            }, cancellationToken);
    }

    public async Task<StoredMediaObject?> OpenReadPrivateAsync(string storageKey, CancellationToken cancellationToken)
    {
        try
        {
            var response = await container.GetBlobClient(storageKey).DownloadStreamingAsync(cancellationToken: cancellationToken);
            return new(response.Value.Content, response.Value.Details.ContentType);
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task DeleteIfExistsAsync(string storageKey, CancellationToken cancellationToken)
        => await container.GetBlobClient(storageKey).DeleteIfExistsAsync(cancellationToken: cancellationToken);

    public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken)
    {
        var connectionString = options.Value.ConnectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        try
        {
            var client = new BlobServiceClient(connectionString);
            await client.GetPropertiesAsync(cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Object storage readiness check failed.");
            return false;
        }
    }
}
