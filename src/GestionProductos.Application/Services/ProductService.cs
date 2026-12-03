using GestionProductos.Application.Abstractions;
using GestionProductos.Application.DTOs;
using GestionProductos.Application.Exceptions;
using GestionProductos.Domain.Entities;

namespace GestionProductos.Application.Services;

public class ProductService(IProductRepository repository, IUnitOfWork unitOfWork, IImageStorage storage)
{
    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken ct)
    {
        var product = Product.Create(request.Name, request.Description, request.Price, request.Stock);

        await repository.AddAsync(product, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Map(product);
    }

    public async Task<List<ProductResponse>> GetAllAsync(CancellationToken ct)
    {
        var products = await repository.GetAllAsync(ct);
        return products.Select(Map).ToList();
    }

    public async Task<ProductResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var product = await FindOrThrowAsync(id, ct);
        return Map(product);
    }

    public async Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken ct)
    {
        var product = await FindOrThrowAsync(id, ct);

        product.Update(request.Name, request.Description, request.Price, request.Stock, request.IsActive);
        await unitOfWork.SaveChangesAsync(ct);

        return Map(product);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var product = await FindOrThrowAsync(id, ct);
        var blobName = product.ImageBlobName;

        repository.Remove(product);
        await unitOfWork.SaveChangesAsync(ct);

        if (blobName is not null)
            await storage.DeleteAsync(blobName, ct);
    }

    private async Task<Product> FindOrThrowAsync(Guid id, CancellationToken ct) =>
        await repository.GetByIdAsync(id, ct)
        ?? throw new NotFoundException("Producto no encontrado.");

    private static ProductResponse Map(Product p) => new(
        p.Id, p.Name, p.Description, p.Price, p.Stock,
        p.IsActive, p.ImageBlobName is not null, p.CreatedAt, p.UpdatedAt);
}