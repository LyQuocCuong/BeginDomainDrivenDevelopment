using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Contracts;

namespace ShopFlow.Inventory.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddInventoryApplication(this IServiceCollection services)
    {
        services.AddBuildingBlocks();
        services.AddHandlersFrom(typeof(DependencyInjection).Assembly);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // The module's public face: other modules resolve IInventoryModule, never a handler or a repository of Inventory.
        services.AddScoped<IInventoryModule, InventoryModule>();
        return services;
    }
}
