using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Domain;

namespace ShopFlow.Inventory.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Lab 27: the whole Inventory module. A connection string → EF Core in the "inventory" schema; none → in memory.</summary>
    public static IServiceCollection AddInventoryModule(this IServiceCollection services, string? connectionString = null)
    {
        services.AddInventoryApplication();

        if (connectionString is null)
        {
            services.AddSingleton(InMemoryStockItemRepository.WithDemoStock());
            services.AddSingleton<IStockItemRepository>(sp => sp.GetRequiredService<InMemoryStockItemRepository>());
            services.AddSingleton<IStockReadModel, InMemoryStockReadModel>();
            services.AddScoped<IInventoryUnitOfWork, InMemoryInventoryUnitOfWork>();
        }
        else
        {
            services.AddDbContext<InventoryDbContext>(options => InventoryDbContext.Configure(options, connectionString));
            services.AddScoped<IStockItemRepository, EfStockItemRepository>();
            services.AddScoped<IStockReadModel, EfStockReadModel>();
            services.AddScoped<IInventoryUnitOfWork, EfInventoryUnitOfWork>();
        }

        return services;
    }
}

/// <summary>For `dotnet ef migrations add … --context InventoryDbContext` (local demo database from docker-compose.yml).</summary>
internal sealed class DesignTimeInventoryDbContextFactory : IDesignTimeDbContextFactory<InventoryDbContext>
{
    public InventoryDbContext CreateDbContext(string[] args) =>
        new((DbContextOptions<InventoryDbContext>)InventoryDbContext.Configure(new DbContextOptionsBuilder<InventoryDbContext>(),
            "Host=localhost;Port=5433;Database=shopflow;Username=shopflow;Password=shopflow_dev").Options);
}
