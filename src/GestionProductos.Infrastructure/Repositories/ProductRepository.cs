using GestionProductos.Application.Abstractions;
using GestionProductos.Domain.Entities;
using GestionProductos.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestionProductos.Infrastructure.Repositories;

public class ProductRepository(AppDbContext db) : IProductRepository
{
    public Task<Product?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<List<Product>> GetAllAsync(CancellationToken ct) =>
        db.Products.AsNoTracking().OrderByDescending(p => p.CreatedAt).ToListAsync(ct);

    public async Task AddAsync(Product product, CancellationToken ct) =>
        await db.Products.AddAsync(product, ct);

    public void Remove(Product product) => db.Products.Remove(product);
}