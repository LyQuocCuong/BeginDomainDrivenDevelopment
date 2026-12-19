using JasperFx;
using JasperFx.Events;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.SharedKernel;
using ShopFlow.TestKit;
using Testcontainers.PostgreSql;
using Weasel.Core;

namespace ShopFlow.Inventory.Tests;

/// <summary>
/// Lab 32 — the Inventory module's event store on a real PostgreSQL (Docker must be running): Marten's tables in the
/// module's own schema, expected versions enforced by the database, events as JSON with their type names, and the
/// upcaster that keeps last month's events readable. Nothing of Ordering here — the module stands alone.
/// </summary>
[Trait("Category", "Integration")]
public sealed class MartenEventStoreTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private ServiceProvider _services = null!;

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        _services = new ServiceCollection().AddInventoryModule(_postgres.GetConnectionString()).BuildServiceProvider();
        await _services.PrepareInventoryStoreAsync(Ct);
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> act)
    {
        await using var scope = _services.CreateAsyncScope();
        return await act(scope.ServiceProvider);
    }

    private Task<StockLevel?> Level(string sku) =>
        InScope(sp => sp.GetRequiredService<IInventoryModule>().GetStockLevelAsync(sku, Ct));

    private Task<Result> Send(ICommand<Result> command) =>
        InScope(sp => sp.GetRequiredService<IDispatcher>().SendAsync(command, Ct));

    private Task<IReadOnlyList<string>> Sql(string sql) => InScope<IReadOnlyList<string>>(async sp =>
        await sp.GetRequiredService<IQuerySession>().AdvancedSql.QueryAsync<string>(sql, Ct));

    [Fact]
    public async Task Prepare_creates_the_event_store_in_the_inventory_schema_with_the_demo_stock_as_events()
    {
        (await Level("IP16-PRO-1TB")).ShouldBe(new StockLevel("IP16-PRO-1TB", 2, 0, 2));

        var tables = await Sql("SELECT table_name FROM information_schema.tables WHERE table_schema = 'inventory'");
        tables.ShouldContain("mt_events");
        tables.ShouldContain("mt_streams");
        tables.ShouldContain("mt_doc_stocksnapshot");           // snapshots are documents…
        tables.ShouldContain("mt_doc_inventoryinboxrecord");    // …and so is Lab 28's inbox

        await _services.PrepareInventoryStoreAsync(Ct);         // twice: nothing more is written
        (await Sql("SELECT id FROM inventory.mt_streams ORDER BY id")).ShouldBe(["APP-PRO2", "CASE-01", "IP16-128", "IP16-PRO-1TB"]);
    }

    [Fact]
    public async Task An_event_is_stored_as_JSON_under_its_type_name_at_its_version_in_the_stream()
    {
        await Send(new ReceiveStockCommand("NEW-PHONE", 10));
        await Send(new AdjustStockCommand("NEW-PHONE", -3, AdjustmentReason.Damaged));

        (await Sql("SELECT version || ' ' || type || ' ' || data::text FROM inventory.mt_events WHERE stream_id = 'NEW-PHONE' ORDER BY version"))
            .ShouldBe(
            [
                """1 stock_received {"sku": "NEW-PHONE", "quantity": 10}""",
                """2 stock_adjusted_v2 {"sku": "NEW-PHONE", "delta": -3, "reason": "Damaged"}""",
            ]);
    }

    [Fact]
    public async Task PostgreSQL_rejects_the_second_of_two_writers_holding_the_same_version()
    {
        await using var first = _services.CreateAsyncScope();
        await using var second = _services.CreateAsyncScope();
        var a = await first.ServiceProvider.GetRequiredService<IStockItemRepository>().FindAsync(new Sku("IP16-PRO-1TB"), Ct);
        var b = await second.ServiceProvider.GetRequiredService<IStockItemRepository>().FindAsync(new Sku("IP16-PRO-1TB"), Ct);
        a!.Reserve(Guid.NewGuid(), new Quantity(2));
        b!.Reserve(Guid.NewGuid(), new Quantity(2));

        await first.ServiceProvider.GetRequiredService<IInventoryUnitOfWork>().SaveChangesAsync(Ct);
        await Should.ThrowAsync<ConcurrencyConflictException>(
            () => second.ServiceProvider.GetRequiredService<IInventoryUnitOfWork>().SaveChangesAsync(Ct));

        (await Level("IP16-PRO-1TB")).ShouldBe(new StockLevel("IP16-PRO-1TB", 2, 2, 0));   // reserved once, not oversold
    }

    [Fact]
    public async Task Two_first_receipts_of_a_new_SKU_cannot_both_start_its_stream()
    {
        await using var first = _services.CreateAsyncScope();
        await using var second = _services.CreateAsyncScope();
        foreach (var scope in new[] { first, second })
        {
            var item = StockItem.Track(new Sku("DUP-START"));
            item.Receive(new Quantity(1));
            await scope.ServiceProvider.GetRequiredService<IStockItemRepository>().AddAsync(item, Ct);
        }

        await first.ServiceProvider.GetRequiredService<IInventoryUnitOfWork>().SaveChangesAsync(Ct);
        await Should.ThrowAsync<ConcurrencyConflictException>(
            () => second.ServiceProvider.GetRequiredService<IInventoryUnitOfWork>().SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Adjustments_written_last_month_in_the_v1_shape_are_upcast_when_read()
    {
        // Last month's code wrote StockAdjusted v1: { "sku", "quantity" }, under the type name "stock_adjusted".
        using (var lastMonth = DocumentStore.For(LastMonthsStore))
        await using (var session = lastMonth.LightweightSession())
        {
            session.Events.StartStream("OLD-CASE", new StockReceived("OLD-CASE", 10), new StockAdjustedV1("OLD-CASE", -3));
            await session.SaveChangesAsync(Ct);
        }
        (await Sql("SELECT type FROM inventory.mt_events WHERE stream_id = 'OLD-CASE' AND version = 2")).ShouldBe(["stock_adjusted"]);

        // Today's code reads it as v2 — the stored JSON is untouched, the upcaster translates it on the way in.
        var history = (await InScope(sp => sp.GetRequiredService<IDispatcher>().QueryAsync(new GetStockHistoryQuery("OLD-CASE"), Ct)))
            .ShouldNotBeNull();
        history.Entries.Select(e => e.Change).ShouldBe(["+10 received", "-3 adjusted (Unspecified)"]);

        // Lab 33: last month's store had no StockLevelView projection — an inline projection only sees the events
        // written THROUGH it. A deploy that adds a projection rebuilds it from the history (through the upcaster too).
        (await Level("OLD-CASE")).ShouldBeNull();
        using (var daemon = await _services.GetRequiredService<IDocumentStore>().BuildProjectionDaemonAsync())
            await daemon.RebuildProjectionAsync(StockLevelMartenProjection.ProjectionName, Ct);
        (await Level("OLD-CASE")).ShouldBe(new StockLevel("OLD-CASE", 7, 0, 7));

        // And new events follow the old ones in the same stream, in the new shape.
        (await Send(new AdjustStockCommand("OLD-CASE", 1, AdjustmentReason.Found))).IsSuccess.ShouldBeTrue();
        (await Level("OLD-CASE"))!.OnHand.ShouldBe(8);
    }

    [Fact]
    public async Task Reservations_and_their_hold_survive_a_reload_from_the_stream_and_from_a_snapshot()
    {
        var orderId = Guid.NewGuid();
        var handlers = typeof(ReserveStockHandler).Assembly;
        var holdUntil = new DateTimeOffset(2099, 1, 1, 0, 0, 0, TimeSpan.Zero);   // Lab 31: the hold's end survives too
        await _services.SendAsync<ReserveStock, StockReply>(handlers,
            new ReserveStock(Guid.NewGuid(), orderId, [new StockLine("APP-PRO2", 4)], holdUntil), Ct);

        (await Level("APP-PRO2")).ShouldBe(new StockLevel("APP-PRO2", 500, 4, 496));
        var item = await InScope(sp => sp.GetRequiredService<IStockItemRepository>().FindAsync(new Sku("APP-PRO2"), Ct));
        item!.Reservations.ShouldHaveSingleItem().HoldUntil.ShouldBe(holdUntil);

        // A snapshot stored by Marten as a document, then loaded back: the same state.
        await InScope(async sp =>
        {
            var session = sp.GetRequiredService<IDocumentSession>();
            session.Store(item.ToSnapshot());
            await session.SaveChangesAsync(Ct);
            return 0;
        });
        var fromSnapshot = await InScope(sp => sp.GetRequiredService<IStockItemRepository>().FindAsync(new Sku("APP-PRO2"), Ct));
        fromSnapshot!.Reservations.ShouldBe(item.Reservations);
        fromSnapshot.Version.ShouldBe(item.Version);

        await _services.SendAsync(handlers, new ReleaseStock(Guid.NewGuid(), orderId, [new StockLine("APP-PRO2", 4)], "test"), Ct);

        (await Level("APP-PRO2"))!.Reserved.ShouldBe(0);   // the release is an event AFTER the snapshot: replayed on top
    }

    /// <summary>The store as last month's code configured it — before StockAdjusted v2 and its upcaster existed.</summary>
    private void LastMonthsStore(StoreOptions opts)
    {
        opts.Connection(_postgres.GetConnectionString());
        opts.DatabaseSchemaName = InventoryEventStore.Schema;
        opts.AutoCreateSchemaObjects = AutoCreate.CreateOrUpdate;
        opts.Events.StreamIdentity = StreamIdentity.AsString;
        opts.UseSystemTextJsonForSerialization(EnumStorage.AsString, Casing.CamelCase);
        opts.Events.MapEventType<StockReceived>("stock_received");
        opts.Events.MapEventType<StockAdjustedV1>("stock_adjusted");
    }

    private sealed record StockAdjustedV1(string Sku, int Quantity);
}
