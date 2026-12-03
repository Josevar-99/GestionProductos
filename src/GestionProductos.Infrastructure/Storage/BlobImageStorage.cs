using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using GestionProductos.Application.Abstractions;

namespace GestionProductos.Infrastructure.Storage;

public class BlobImageStorage(BlobContainerClient container) : IImageStorage
{
    public async Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken ct)
    {
        var blob = container.GetBlobClient(blobName);

        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        }, ct);
    }

    public async Task<(Stream Content, string ContentType)?> DownloadAsync(string blobName, CancellationToken ct)
    {
        var blob = container.GetBlobClient(blobName);

        var exists = await blob.ExistsAsync(ct);
        if (!exists.Value)
            return null;

        var result = await blob.DownloadStreamingAsync(cancellationToken: ct);
        return (result.Value.Content, result.Value.Details.ContentType);
    }

    public Task DeleteAsync(string blobName, CancellationToken ct) =>
        container.GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: ct);
}