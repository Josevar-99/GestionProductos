using GestionProductos.Domain.Exceptions;

namespace GestionProductos.Domain.Entities;

public class Product
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public string? ImageBlobName { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Product() { }

    public static Product Create(string name, string? description, decimal price, int stock)
    {
        var product = new Product { Id = Guid.NewGuid() };
        product.Update(name, description, price, stock, true);
        return product;
    }

    public void Update(string name, string? description, decimal price, int stock, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("El nombre del producto es obligatorio.");
        if (price <= 0)
            throw new DomainException("El precio debe ser mayor que cero.");
        if (stock < 0)
            throw new DomainException("El stock no puede ser negativo.");

        Name = name.Trim();
        Description = description;
        Price = price;
        Stock = stock;
        IsActive = isActive;
    }

    public void SetImage(string blobName) => ImageBlobName = blobName;
    public void RemoveImage() => ImageBlobName = null;
}