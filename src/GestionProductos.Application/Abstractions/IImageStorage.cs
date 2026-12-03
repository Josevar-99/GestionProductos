namespace GestionProductos.Application.Abstractions;

public interface IImageStorage
{
    Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken ct);
    Task<(Stream Content, string ContentType)?> DownloadAsync(string blobName, CancellationToken ct);
    Task DeleteAsync(string blobName, CancellationToken ct);
}