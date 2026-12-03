using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using GestionProductos.Application.Abstractions;
using GestionProductos.Infrastructure.Persistence;
using GestionProductos.Infrastructure.Repositories;
using GestionProductos.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionProductos.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("Default")));

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddSingleton(_ =>
        {
            var serviceClient = new BlobServiceClient(config["Storage:ConnectionString"]);
            var container = serviceClient.GetBlobContainerClient(config["Storage:ContainerName"]);
            container.CreateIfNotExists(PublicAccessType.None);   // contenedor PRIVADO
            return container;
        });
        services.AddScoped<IImageStorage, BlobImageStorage>();

        return services;
    }
}