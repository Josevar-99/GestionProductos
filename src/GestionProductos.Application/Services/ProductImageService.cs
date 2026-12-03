using GestionProductos.Application.Abstractions;
using GestionProductos.Application.Exceptions;

namespace GestionProductos.Application.Services;

public class ProductImageService(IProductRepository repository, IUnitOfWork unitOfWork, IImageStorage storage)
{
    private const long MaxSizeBytes = 5 * 1024 * 1024;

    private static readonly Dictionary<string, string> AllowedExtensions = new()
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    public async Task UploadAsync(Guid productId, Stream content, string fileName, long length, CancellationToken ct)
    {
        var product = await repository.GetByIdAsync(productId, ct)
            ?? throw new NotFoundException("Producto no encontrado.");

        if (length <= 0)
            throw new InvalidImageException("El archivo está vacío.");
        if (length > MaxSizeBytes)
            throw new InvalidImageException("La imagen no puede superar los 5 MB.");

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.TryGetValue(extension, out var contentType))
            throw new InvalidImageException("Solo se permiten imágenes JPG, PNG o WebP.");

        // Se copia a memoria (máximo 5 MB) para poder leer los primeros bytes y luego subirla completa.
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);

        if (buffer.Length > MaxSizeBytes)
            throw new InvalidImageException("La imagen no puede superar los 5 MB.");
        if (!HasValidSignature(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), contentType))
            throw new InvalidImageException("El contenido del archivo no corresponde a una imagen válida.");

        buffer.Position = 0;

        var oldBlobName = product.ImageBlobName;
        var newBlobName = $"{productId}/{Guid.NewGuid()}{extension}";

        await storage.UploadAsync(newBlobName, buffer, contentType, ct);   // 1) sube la nueva

        product.SetImage(newBlobName);
        await unitOfWork.SaveChangesAsync(ct);                              // 2) guarda en BD

        if (oldBlobName is not null)
            await storage.DeleteAsync(oldBlobName, ct);                     // 3) borra la anterior
    }

    public async Task<(Stream Content, string ContentType)> GetAsync(Guid productId, CancellationToken ct)
    {
        var product = await repository.GetByIdAsync(productId, ct)
            ?? throw new NotFoundException("Producto no encontrado.");

        if (product.ImageBlobName is null)
            throw new NotFoundException("El producto no tiene imagen.");

        var image = await storage.DownloadAsync(product.ImageBlobName, ct)
            ?? throw new NotFoundException("No se encontró la imagen en el almacenamiento.");

        return image;
    }

    private static bool HasValidSignature(ReadOnlySpan<byte> bytes, string contentType) => contentType switch
    {
        "image/jpeg" => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
        "image/png" => bytes.Length >= 4 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47,
        "image/webp" => bytes.Length >= 12
                        && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46   // "RIFF"
                        && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50, // "WEBP"
        _ => false
    };
}