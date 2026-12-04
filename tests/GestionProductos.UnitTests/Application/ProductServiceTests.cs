using GestionProductos.Application.Abstractions;
using GestionProductos.Application.DTOs;
using GestionProductos.Application.Exceptions;
using GestionProductos.Application.Services;
using GestionProductos.Domain.Entities;
using GestionProductos.Domain.Exceptions;
using NSubstitute;

namespace GestionProductos.UnitTests.Application;

public class ProductServiceTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IImageStorage _storage = Substitute.For<IImageStorage>();
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _service = new ProductService(_repository, _unitOfWork, _storage);
    }

    // Crea un producto válido y hace que el repositorio falso lo devuelva al buscarlo por su Id.
    private Product GivenExistingProduct(string? blobName = null)
    {
        var product = Product.Create("Mouse", "Inalámbrico", 50m, 10);
        if (blobName is not null)
            product.SetImage(blobName);

        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);
        return product;
    }

    // ---------- CREATE ----------

    [Fact]
    public async Task Create_WithValidData_SavesAndReturnsResponse()
    {
        var request = new CreateProductRequest("Teclado", "Mecánico", 120m, 7);

        var response = await _service.CreateAsync(request, CancellationToken.None);

        await _repository.Received(1).AddAsync(
            Arg.Is<Product>(p => p.Name == "Teclado" && p.Price == 120m),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

        Assert.Equal("Teclado", response.Name);
        Assert.Equal(120m, response.Price);
        Assert.Equal(7, response.Stock);
        Assert.True(response.IsActive);
        Assert.False(response.HasImage);
    }

    [Fact]
    public async Task Create_WithInvalidPrice_ThrowsAndDoesNotSave()
    {
        var request = new CreateProductRequest("Teclado", null, 0m, 7);

        await Assert.ThrowsAsync<DomainException>(() => _service.CreateAsync(request, CancellationToken.None));

        await _repository.DidNotReceive().AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    // ---------- READ ----------

    [Fact]
    public async Task GetAll_ReturnsAllProductsMapped()
    {
        var products = new List<Product>
        {
            Product.Create("Mouse", null, 50m, 10),
            Product.Create("Teclado", null, 120m, 5)
        };
        _repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(products);

        var result = await _service.GetAllAsync(CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, r => r.Name == "Mouse");
        Assert.Contains(result, r => r.Name == "Teclado");
    }

    [Fact]
    public async Task GetById_WithExistingProduct_ReturnsIt()
    {
        var product = GivenExistingProduct(blobName: "abc/foto.png");

        var response = await _service.GetByIdAsync(product.Id, CancellationToken.None);

        Assert.Equal(product.Id, response.Id);
        Assert.Equal("Mouse", response.Name);
        Assert.True(response.HasImage);
    }

    [Fact]
    public async Task GetById_WhenNotFound_Throws()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Product?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    // ---------- UPDATE ----------

    [Fact]
    public async Task Update_WithValidData_ChangesProductAndSaves()
    {
        var product = GivenExistingProduct();
        var request = new UpdateProductRequest("Teclado", "Mecánico", 120m, 3, false);

        var response = await _service.UpdateAsync(product.Id, request, CancellationToken.None);

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

        Assert.Equal("Teclado", product.Name);
        Assert.Equal(120m, product.Price);
        Assert.Equal(3, product.Stock);
        Assert.False(product.IsActive);

        Assert.Equal("Teclado", response.Name);
        Assert.False(response.IsActive);
    }

    [Fact]
    public async Task Update_WithInvalidData_ThrowsAndDoesNotSave()
    {
        var product = GivenExistingProduct();
        var request = new UpdateProductRequest("Mouse", null, 50m, -1, true);   // stock negativo

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.UpdateAsync(product.Id, request, CancellationToken.None));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_WhenNotFound_ThrowsAndDoesNotSave()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Product?)null);
        var request = new UpdateProductRequest("Mouse", null, 50m, 1, true);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateAsync(Guid.NewGuid(), request, CancellationToken.None));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    // ---------- DELETE ----------

    [Fact]
    public async Task Delete_WithImage_DeletesFromDatabaseThenBlob()
    {
        var product = GivenExistingProduct(blobName: "abc/foto.png");

        await _service.DeleteAsync(product.Id, CancellationToken.None);

        Received.InOrder(() =>
        {
            _repository.Remove(product);
            _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>());
            _storage.DeleteAsync("abc/foto.png", Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Delete_WithoutImage_DoesNotTouchStorage()
    {
        var product = GivenExistingProduct();

        await _service.DeleteAsync(product.Id, CancellationToken.None);

        _repository.Received(1).Remove(product);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _storage.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_WhenNotFound_ThrowsAndDeletesNothing()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Product?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.DeleteAsync(Guid.NewGuid(), CancellationToken.None));

        _repository.DidNotReceive().Remove(Arg.Any<Product>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await _storage.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}