using GestionProductos.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GestionProductos.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ProductService>();
        services.AddScoped<ProductImageService>();
        return services;
    }
}