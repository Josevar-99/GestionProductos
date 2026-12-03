using GestionProductos.Application.Abstractions;
using GestionProductos.Application.Exceptions;
using GestionProductos.Application.Services;
using GestionProductos.Domain.Entities;
using NSubstitute;

namespace GestionProductos.UnitTests.Application;

public class ProductImageServiceTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IImageStorage _storage = Substitute.For<IImageStorage>();
    private readonly ProductImageService _service;
    private readonly Product _product = Product.Create("Mouse", null, 10m, 5);

    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public ProductImageServiceTests()
    {
        _service = new ProductImageService(_repository, _unitOfWork, _storage);
        _repository.GetByIdAsync(_product.Id, Arg.Any<CancellationToken>()).Returns(_product);
    }

    [Fact]
    public async Task Upload_WithValidPng_StoresBlobAndSetsImage()
    {
        using var stream = new MemoryStream(PngBytes);

        await _service.UploadAsync(_product.Id, stream, "foto.png", PngBytes.Length, CancellationToken.None);

        await _storage.Received(1).UploadAsync(Arg.Any<string>(), Arg.Any<Stream>(), "image/png", Arg.Any<CancellationToken>());
        Assert.NotNull(_product.ImageBlobName);
    }

    [Fact]
    public async Task Upload_WithGif_Throws()
    {
        using var stream = new MemoryStream(PngBytes);

        await Assert.ThrowsAsync<InvalidImageException>(() =>
            _service.UploadAsync(_product.Id, stream, "animacion.gif", PngBytes.Length, CancellationToken.None));
    }

    [Fact]
    public async Task Upload_LargerThan5MB_Throws()
    {
        using var stream = new MemoryStream(PngBytes);

        await Assert.ThrowsAsync<InvalidImageException>(() =>
            _service.UploadAsync(_product.Id, stream, "grande.png", 6 * 1024 * 1024, CancellationToken.None));
    }

    [Fact]
    public async Task Upload_WithFakeContent_Throws()
    {
        using var stream = new MemoryStream([0x4D, 0x5A, 0x90, 0x00]); // cabecera de un .exe

        await Assert.ThrowsAsync<InvalidImageException>(() =>
            _service.UploadAsync(_product.Id, stream, "falso.png", 4, CancellationToken.None));
    }

    [Fact]
    public async Task Upload_ReplacingImage_DeletesOldBlob()
    {
        _product.SetImage("viejo/imagen.png");
        using var stream = new MemoryStream(PngBytes);

        await _service.UploadAsync(_product.Id, stream, "nueva.png", PngBytes.Length, CancellationToken.None);

        await _storage.Received(1).DeleteAsync("viejo/imagen.png", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Upload_ProductNotFound_Throws()
    {
        using var stream = new MemoryStream(PngBytes);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UploadAsync(Guid.NewGuid(), stream, "foto.png", PngBytes.Length, CancellationToken.None));
    }
}