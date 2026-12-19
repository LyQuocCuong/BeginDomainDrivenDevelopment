using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Domain;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Tests;

/// <summary>
/// Lab 32 — the module's event store, in memory (fast): streams, expected versions, snapshots, the history. The same
/// behaviour is checked against Marten and PostgreSQL in <see cref="MartenEventStoreTests"/>.
/// </summary>
public sealed class StockEventStoreTests : IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 19, 8, 0, 0, TimeSpan.Zero));
    private readonly ServiceProvider _services;

    public StockEventStoreTests()
    {
        var services = new ServiceCollection().AddSingleton<TimeProvider>(_clock);
        services.Replace(ServiceDescriptor.Singleton(new SnapshotPolicy(Every: 3)));
        _services = services.AddInventoryModule().BuildServiceProvider();
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    private InMemoryEventStreams Streams => _services.GetRequiredService<InMemoryEventStreams>();

    private async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> act)
    {
        await using var scope = _services.CreateAsyncScope();
        return await act(scope.ServiceProvider);
    }

    private Task<Result> Send(ICommand<Result> command) =>
        InScope(sp => sp.GetRequiredService<IDispatcher>().SendAsync(command, Ct));

    private Task<StockHistory?> History(string sku) =>
        InScope(sp => sp.GetRequiredService<IDispatcher>().QueryAsync(new GetStockHistoryQuery(sku), Ct));

    [Fact]
    public async Task Each_SKU_is_one_stream_that_starts_with_its_first_receipt()
    {
        (await Send(new ReceiveStockCommand("NEW-PHONE", 10))).IsSuccess.ShouldBeTrue();
        (await Send(new ReceiveStockCommand("NEW-PHONE", 5))).IsSuccess.ShouldBeTrue();

        Streams.Stream("NEW-PHONE").Select(e => (e.Version, e.Event)).ShouldBe(
        [
            (1L, new StockReceived("NEW-PHONE", 10)),
            (2L, new StockReceived("NEW-PHONE", 5)),
        ]);
    }

    [Fact]
    public async Task The_history_explains_why_the_stock_is_7()
    {
        // The accountant's question, answered by the stream itself.
        await Send(new ReceiveStockCommand("WATCH-S9", 10));
        await Send(new AdjustStockCommand("WATCH-S9", -2, AdjustmentReason.Damaged));
        await Send(new AdjustStockCommand("WATCH-S9", -1, AdjustmentReason.Stocktake));

        var history = (await History("WATCH-S9")).ShouldNotBeNull();

        history.OnHand.ShouldBe(7);
        history.Entries.Select(e => (e.Version, e.Event, e.Change, e.OnHand)).ShouldBe(
        [
            (1L, nameof(StockReceived), "+10 received", 10),
            (2L, nameof(StockAdjusted), "-2 adjusted (Damaged)", 8),
            (3L, nameof(StockAdjusted), "-1 adjusted (Stocktake)", 7),
        ]);
        history.Entries.ShouldAllBe(e => e.RecordedAt == _clock.GetUtcNow());
    }

    [Fact]
    public async Task An_unknown_SKU_has_no_history() => (await History("NOPE-1")).ShouldBeNull();

    [Fact]
    public async Task A_new_adjustment_must_say_why()
    {
        var adjusted = await Send(new AdjustStockCommand("IP16-128", -1, AdjustmentReason.Unspecified));

        adjusted.IsFailure.ShouldBeTrue();
        Streams.Stream("IP16-128").Count.ShouldBe(1);
    }

    [Fact]
    public async Task Of_two_writers_holding_the_same_version_the_second_is_rejected()
    {
        // Optimistic concurrency: two requests load IP16-PRO-1TB at version 1 (2 units) and both promise the 2 units.
        await using var first = _services.CreateAsyncScope();
        await using var second = _services.CreateAsyncScope();
        var a = await first.ServiceProvider.GetRequiredService<IStockItemRepository>().FindAsync(new Sku("IP16-PRO-1TB"), Ct);
        var b = await second.ServiceProvider.GetRequiredService<IStockItemRepository>().FindAsync(new Sku("IP16-PRO-1TB"), Ct);
        a!.Reserve(Guid.NewGuid(), new Quantity(2)).IsSuccess.ShouldBeTrue();
        b!.Reserve(Guid.NewGuid(), new Quantity(2)).IsSuccess.ShouldBeTrue();   // each thinks it got the last units

        await first.ServiceProvider.GetRequiredService<IInventoryUnitOfWork>().SaveChangesAsync(Ct);
        await Should.ThrowAsync<ConcurrencyConflictException>(
            () => second.ServiceProvider.GetRequiredService<IInventoryUnitOfWork>().SaveChangesAsync(Ct));

        Streams.Stream("IP16-PRO-1TB").Count.ShouldBe(2);   // received + ONE reservation: never oversold
    }

    [Fact]
    public async Task A_snapshot_is_saved_when_a_stream_crosses_every_third_event()
    {
        await Send(new ReceiveStockCommand("CABLE-C", 10));                                // version 1
        await Send(new AdjustStockCommand("CABLE-C", -1, AdjustmentReason.Damaged));       // version 2
        Streams.Snapshot("CABLE-C").ShouldBeNull();

        await Send(new AdjustStockCommand("CABLE-C", -1, AdjustmentReason.Damaged));       // version 3 → snapshot
        await Send(new ReceiveStockCommand("CABLE-C", 4));                                 // version 4

        var snapshot = Streams.Snapshot("CABLE-C").ShouldNotBeNull();
        (snapshot.Version, snapshot.OnHand, snapshot.Reservations.Count).ShouldBe((3L, 8, 0));   // the state at version 3
        (await Level("CABLE-C")).ShouldBe((12, 4L));
    }

    [Fact]
    public async Task Loading_starts_from_the_snapshot_and_replays_only_the_events_after_it()
    {
        await Send(new ReceiveStockCommand("CABLE-C", 10));
        // A snapshot that LIES (the stream says 10): proof that the repository trusts it and does not replay version 1.
        Streams.SaveSnapshot(new StockSnapshot("CABLE-C", 1, 999, []));

        (await Level("CABLE-C")).ShouldBe((999, 1L));
    }

    [Fact]
    public async Task A_snapshot_of_an_older_shape_is_ignored_and_the_whole_stream_replayed()
    {
        await Send(new ReceiveStockCommand("CABLE-C", 10));
        Streams.SaveSnapshot(new StockSnapshot("CABLE-C", 1, 999, [], Shape: StockSnapshot.CurrentShape - 1));

        (await Level("CABLE-C")).ShouldBe((10, 1L));
    }

    private Task<(int OnHand, long Version)> Level(string sku) => InScope(async sp =>
    {
        var item = await sp.GetRequiredService<IStockItemRepository>().FindAsync(new Sku(sku), Ct);
        return (item!.OnHand, item.Version);
    });
}
