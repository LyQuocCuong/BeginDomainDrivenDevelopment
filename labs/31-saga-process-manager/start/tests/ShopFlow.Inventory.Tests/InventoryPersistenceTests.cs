using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.TestKit;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;
using Testcontainers.PostgreSql;

namespace ShopFlow.Inventory.Tests;

/// <summary>
/// The Inventory module against a real PostgreSQL (Docker must be running): its own migrations, in its own schema,
/// with its own history table. Nothing of Ordering is migrated here — the module stands alone.
/// </summary>
[Trait("Category", "Integration")]
public sealed class InventoryPersistenceTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private ServiceProvider _services = null!;

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        _services = new ServiceCollection().AddInventoryModule(_postgres.GetConnectionString()).BuildServiceProvider();
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<InventoryDbContext>().Database.MigrateAsync(Ct);
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private async Task<StockLevel?> Level(string sku)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IInventoryModule>().GetStockLevelAsync(sku, Ct);
    }

    [Fact]
    public async Task The_migration_creates_the_inventory_schema_with_the_demo_stock()
    {
        (await Level("IP16-PRO-1TB")).ShouldBe(new StockLevel("IP16-PRO-1TB", 2, 0, 2));

        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
        var tables = await db.Database.SqlQuery<string>(
            $"SELECT table_schema || '.' || table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'inventory' ORDER BY 1")
            .ToListAsync(Ct);
        tables.ShouldBe(["inventory.StockItems", "inventory.InboxMessages", "inventory.__EFMigrationsHistory"], ignoreOrder: true);   // Lab 28: + the inbox
    }

    [Fact]
    public async Task Reservations_survive_a_round_trip_through_the_jsonb_column()
    {
        var orderId = Guid.NewGuid();
        var handlers = typeof(ReserveStockHandler).Assembly;
        var holdUntil = new DateTimeOffset(2099, 1, 1, 0, 0, 0, TimeSpan.Zero);   // Lab 31: the hold's end survives too
        await _services.SendAsync<ReserveStock, StockReply>(handlers,
            new ReserveStock(Guid.NewGuid(), orderId, [new StockLine("APP-PRO2", 4)], holdUntil), Ct);

        (await Level("APP-PRO2")).ShouldBe(new StockLevel("APP-PRO2", 500, 4, 496));
        await using (var scope = _services.CreateAsyncScope())
        {
            var item = await scope.ServiceProvider.GetRequiredService<IStockItemRepository>().FindAsync(new Sku("APP-PRO2"), Ct);
            item!.Reservations.ShouldHaveSingleItem().HoldUntil.ShouldBe(holdUntil);
        }

        await _services.SendAsync(handlers, new ReleaseStock(Guid.NewGuid(), orderId, [new StockLine("APP-PRO2", 4)], "test"), Ct);

        (await Level("APP-PRO2"))!.Reserved.ShouldBe(0);
    }
}
