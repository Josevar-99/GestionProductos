namespace GestionProductos.Application.DTOs;

public record CreateProductRequest(string Name, string? Description, decimal Price, int Stock);

public record UpdateProductRequest(string Name, string? Description, decimal Price, int Stock, bool IsActive);

public record ProductResponse(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    bool IsActive,
    bool HasImage,
    DateTime CreatedAt,
    DateTime UpdatedAt);