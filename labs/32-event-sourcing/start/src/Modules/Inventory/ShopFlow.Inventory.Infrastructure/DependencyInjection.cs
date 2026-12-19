using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Domain;

namespace ShopFlow.Inventory.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Lab 27: the whole Inventory module. Lab 32: a connection string → Marten's event store in the "inventory" schema;
    /// none → an in-memory event store. Either way the stock is EVENT-SOURCED: the same repository, the same fold.
    /// </summary>
    public static IServiceCollection AddInventoryModule(this IServiceCollection services, string? connectionString = null)
    {
        services.AddInventoryApplication();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(SnapshotPolicy.Default);

        if (connectionString is null)
        {
            services.AddSingleton(sp => InMemoryEventStreams.WithDemoStock(sp.GetRequiredService<TimeProvider>()));
            services.AddSingleton<InMemoryInbox>();
            services.AddScoped<InMemoryInventoryInbox>();
            services.AddScoped<IInventoryInbox>(sp => sp.GetRequiredService<InMemoryInventoryInbox>());
            services.AddScoped<IStockEventStore, InMemoryStockEventStore>();
        }
        else
        {
            // Inventory is the only module on Marten, so it may own the default store. A second module on Marten would
            // get a SEPARATE store (AddMartenStore<T>) — modules never share a session, as they never share a DbContext.
            services.AddMarten(opts => InventoryEventStore.Configure(opts, connectionString)).UseLightweightSessions();
            services.AddScoped<IStockEventStore>(sp => new MartenStockEventStore(sp.GetRequiredService<IDocumentSession>()));
            services.AddScoped<IInventoryInbox>(sp =>
                new MartenInventoryInbox(sp.GetRequiredService<IDocumentSession>(), sp.GetRequiredService<TimeProvider>()));
        }

        services.AddScoped(sp => new EventSourcedStockItemRepository(sp.GetRequiredService<IStockEventStore>()));
        services.AddScoped<IStockItemRepository>(sp => sp.GetRequiredService<EventSourcedStockItemRepository>());
        services.AddScoped<IInventoryUnitOfWork, EventSourcedInventoryUnitOfWork>();
        services.AddScoped<IStockReadModel, EventSourcedStockReadModel>();
        services.AddScoped<IStockEventLog, StockEventLog>();
        return services;
    }

    /// <summary>Development and tests: the Marten tables and the demo stock (nothing to do in memory).</summary>
    public static async Task PrepareInventoryStoreAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        if (services.GetService<IDocumentStore>() is { } store)
            await InventoryEventStore.PrepareAsync(store, ct);
    }
}
