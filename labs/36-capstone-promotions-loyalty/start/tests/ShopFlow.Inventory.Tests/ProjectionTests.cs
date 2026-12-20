using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Domain;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Tests;

/// <summary>
/// Lab 33 — projections in memory (fast): the inline StockLevelView, the async StockActivityView and its daemon
/// (checkpoint, batches, crashes, rebuilds). Against Marten and PostgreSQL: <see cref="MartenProjectionTests"/>.
/// </summary>
public sealed class ProjectionTests : IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 19, 8, 0, 0, TimeSpan.Zero));
    private readonly ServiceProvider _services;

    public ProjectionTests() =>
        // No host: the daemon runs only when a test says so (CatchUpAsync) — the moment "a bit later" is explicit.
        _services = new ServiceCollection().AddSingleton<TimeProvider>(_clock).AddInventoryModule().BuildServiceProvider();

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    private InMemoryProjectionDaemon Daemon => _services.GetRequiredService<InMemoryProjectionDaemon>();

    private InMemoryEventStreams Streams => _services.GetRequiredService<InMemoryEventStreams>();

    private async Task Send(ICommand<Result> command)
    {
        await using var scope = _services.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(command, Ct)).IsSuccess.ShouldBeTrue();
    }

    private async Task<T> Query<T>(IQuery<T> query)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().QueryAsync(query, Ct);
    }

    private StockActivityView Activity(string sku) => Daemon.Views.Single(v => v.Id == sku);

    private async Task OnCableC(Action<StockItem> change)
    {
        await using var scope = _services.CreateAsyncScope();
        var item = await scope.ServiceProvider.GetRequiredService<IStockItemRepository>().FindAsync(new Sku("CABLE-C"), Ct);
        change(item!);
        await scope.ServiceProvider.GetRequiredService<IInventoryUnitOfWork>().SaveChangesAsync(Ct);
    }

    /// <summary>A little history on CABLE-C — 5 events: 10 in, 2 broken, a 1-hour hold that expires, 1 found.</summary>
    private async Task SomeActivityOnCableC()
    {
        await Send(new ReceiveStockCommand("CABLE-C", 10));
        await Send(new AdjustStockCommand("CABLE-C", -2, AdjustmentReason.Damaged));
        await OnCableC(i => i.Reserve(Guid.NewGuid(), new Quantity(3), _clock.GetUtcNow().AddHours(1)).IsSuccess.ShouldBeTrue());
        _clock.Advance(TimeSpan.FromHours(2));
        await OnCableC(i => i.ReleaseExpired(_clock.GetUtcNow()));
        await Send(new AdjustStockCommand("CABLE-C", 1, AdjustmentReason.Found));
    }

    [Fact]
    public async Task The_inline_stock_level_is_up_to_date_in_the_same_commit_as_the_events()
    {
        await Send(new ReceiveStockCommand("CABLE-C", 10));

        // No daemon ran: the view was written with the event.
        Streams.Levels.Single(l => l.Id == "CABLE-C").ShouldBe(new StockLevelView("CABLE-C", 10, 0, 1, _clock.GetUtcNow()));
        (await Query(new GetStockLevelsQuery(["CABLE-C"]))).ShouldHaveSingleItem().Available.ShouldBe(10);
    }

    [Fact]
    public async Task The_inline_view_always_agrees_with_the_aggregate()
    {
        await SomeActivityOnCableC();

        await using var scope = _services.CreateAsyncScope();
        var item = await scope.ServiceProvider.GetRequiredService<IStockItemRepository>().FindAsync(new Sku("CABLE-C"), Ct);
        var view = Streams.Levels.Single(l => l.Id == "CABLE-C");
        (view.OnHand, view.Reserved, view.Available, view.Version).ShouldBe((item!.OnHand, item.Reserved, item.Available, item.Version));
        (view.OnHand, view.Reserved).ShouldBe((9, 0));
    }

    [Fact]
    public async Task The_async_activity_is_behind_until_the_daemon_catches_up()
    {
        var before = await Query(new GetProjectionProgressQuery());
        await SomeActivityOnCableC();

        var behind = await Query(new GetProjectionProgressQuery());
        behind.Behind.ShouldBe(before.Behind + 5);                    // 5 new events, none projected yet
        Daemon.Views.ShouldNotContain(v => v.Id == "CABLE-C");

        await Daemon.CatchUpAsync(Ct);

        (await Query(new GetProjectionProgressQuery())).Behind.ShouldBe(0);
        Activity("CABLE-C").ShouldBe(new StockActivityView("CABLE-C",
            Received: 10, WrittenOff: 2, Found: 1, ReservationsMade: 1, HoldsExpired: 1, ReservationsReleased: 0,
            Version: 5, LastActivityAt: _clock.GetUtcNow()));
    }

    [Fact]
    public async Task A_daemon_that_crashes_before_saving_its_checkpoint_still_counts_each_event_once()
    {
        await SomeActivityOnCableC();
        Daemon.BatchSize = 2;
        var crashes = 1;
        Daemon.CrashBeforeCheckpoint = () => crashes-- > 0;   // the first batch is projected, its checkpoint is not saved

        await Should.ThrowAsync<ProjectionDaemonCrashedException>(() => Daemon.CatchUpAsync(Ct));
        Daemon.Checkpoint.ShouldBe(0);
        await Daemon.CatchUpAsync(Ct);                         // restarts from the checkpoint: the first batch AGAIN

        Activity("IP16-128").Received.ShouldBe(50);            // demo stock, in the batch that was read twice
        Activity("CABLE-C").Received.ShouldBe(10);
        Daemon.Checkpoint.ShouldBe(Streams.LatestPosition);
    }

    [Fact]
    public async Task A_rebuild_gives_exactly_the_views_the_live_projection_built()
    {
        await SomeActivityOnCableC();
        await Daemon.CatchUpAsync(Ct);
        var live = Daemon.Views.OrderBy(v => v.Id).ToList();

        _clock.Advance(TimeSpan.FromDays(30));   // a rebuild next month must not see "now" anywhere
        await Daemon.RebuildAsync(Ct);

        Daemon.Views.OrderBy(v => v.Id).ShouldBe(live);
    }

    [Fact]
    public async Task A_rebuild_interrupted_by_a_crash_and_resumed_gives_the_same_numbers()
    {
        await SomeActivityOnCableC();
        await Daemon.CatchUpAsync(Ct);
        var live = Daemon.Views.OrderBy(v => v.Id).ToList();

        Daemon.BatchSize = 3;
        var batches = 0;
        Daemon.CrashBeforeCheckpoint = () => ++batches == 2;   // the rebuild dies in its second batch
        await using (var scope = _services.CreateAsyncScope())
            await Should.ThrowAsync<ProjectionDaemonCrashedException>(() =>
                scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(new RebuildStockActivityCommand(), Ct));

        await Daemon.CatchUpAsync(Ct);   // resumes after the first batch; the second is projected a second time

        Daemon.Views.OrderBy(v => v.Id).ShouldBe(live);
    }

    [Fact]
    public void A_projection_applies_an_event_delivered_twice_only_once()
    {
        var received = new ProjectedEvent(Position: 7, Version: 1, DateTimeOffset.UnixEpoch, new StockReceived("CABLE-C", 10));

        var once = StockLevelProjection.Evolve(null, "CABLE-C", received);
        var twice = StockLevelProjection.Evolve(once, "CABLE-C", received);

        twice.ShouldBe(once);
        StockActivityProjection.Evolve(StockActivityProjection.Evolve(null, "CABLE-C", received), "CABLE-C", received)
            .Received.ShouldBe(10);
    }

    [Fact]
    public async Task The_dashboard_joins_both_projections_and_says_how_far_behind_it_is()
    {
        await Daemon.CatchUpAsync(Ct);
        await Send(new AdjustStockCommand("IP16-128", -45, AdjustmentReason.Stocktake));   // 50 → 5: now low

        var dashboard = await Query(new GetInventoryDashboardQuery(LowStockOnly: true));

        dashboard.Progress.Behind.ShouldBe(1);
        dashboard.Rows.Select(r => r.Sku).ShouldBe(["IP16-128", "IP16-PRO-1TB"]);
        var row = dashboard.Rows[0];
        (row.OnHand, row.IsLow).ShouldBe((5, true));   // the stock: inline, exact
        row.WrittenOff.ShouldBe(0);                     // the activity: not projected yet

        await Daemon.CatchUpAsync(Ct);
        (await Query(new GetInventoryDashboardQuery(LowStockOnly: true))).Rows[0].WrittenOff.ShouldBe(45);
    }
}
