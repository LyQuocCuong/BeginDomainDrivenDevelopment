using Marten;
using Marten.Events;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Domain;
using ShopFlow.Inventory.Infrastructure;
using Testcontainers.PostgreSql;

namespace ShopFlow.Inventory.Tests;

/// <summary>
/// Lab 33 — Marten's projections on a real PostgreSQL (Docker must be running). No host here, so no async daemon runs
/// by itself: a test starts one when it wants the activity to catch up — the "a moment later" made explicit.
/// </summary>
[Trait("Category", "Integration")]
public sealed class MartenProjectionTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private ServiceProvider _services = null!;

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        _services = new ServiceCollection().AddLogging()   // Marten's daemon coordinator logs
            .AddInventoryModule(_postgres.GetConnectionString()).BuildServiceProvider();
        await _services.PrepareInventoryStoreAsync(Ct);
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private IDocumentStore Store => _services.GetRequiredService<IDocumentStore>();

    private async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> act)
    {
        await using var scope = _services.CreateAsyncScope();
        return await act(scope.ServiceProvider);
    }

    private async Task Send(ICommand<Result> command) =>
        (await InScope(sp => sp.GetRequiredService<IDispatcher>().SendAsync(command, Ct))).IsSuccess.ShouldBeTrue();

    private Task<ProjectionProgress> Progress() =>
        InScope(sp => sp.GetRequiredService<IStockActivityViews>().ProgressAsync(Ct));

    private async Task<T?> Load<T>(string id) where T : notnull
    {
        await using var session = Store.QuerySession();
        return await session.LoadAsync<T>(id, Ct);
    }

    /// <summary>What the async daemon of the API does all day: start, catch up with every event, (here) stop.</summary>
    private async Task RunTheDaemonUntilCaughtUp()
    {
        using var daemon = await Store.BuildProjectionDaemonAsync();
        await daemon.StartAllAsync();
        await Store.WaitForNonStaleProjectionDataAsync(TimeSpan.FromSeconds(30));
        await daemon.StopAllAsync();
    }

    [Fact]
    public async Task The_inline_projection_is_written_in_the_events_transaction_and_the_async_one_is_not()
    {
        await Send(new ReceiveStockCommand("NEW-PHONE", 10));

        (await Load<StockLevelView>("NEW-PHONE")).ShouldNotBeNull().OnHand.ShouldBe(10);   // inline: already there
        (await Load<StockActivityView>("NEW-PHONE")).ShouldBeNull();                       // async: not yet
        (await Progress()).Behind.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task The_async_daemon_catches_up_and_records_how_far_it_came()
    {
        await Send(new ReceiveStockCommand("NEW-PHONE", 10));
        await Send(new AdjustStockCommand("NEW-PHONE", -3, AdjustmentReason.Lost));

        await RunTheDaemonUntilCaughtUp();

        var activity = (await Load<StockActivityView>("NEW-PHONE")).ShouldNotBeNull();
        (activity.Received, activity.WrittenOff, activity.Version).ShouldBe((10, 3, 2L));
        var progress = await Progress();
        progress.Behind.ShouldBe(0);
        progress.ProjectedPosition.ShouldBe(progress.LatestPosition);

        await using var session = Store.QuerySession();
        var marks = await session.AdvancedSql.QueryAsync<string>(
            "SELECT name FROM inventory.mt_event_progression", Ct);
        marks.ShouldContain("StockActivity:All");   // the daemon's checkpoint, one row per projection shard
    }

    [Fact]
    public async Task A_rebuild_replaces_a_wrong_view_with_what_the_events_say()
    {
        await Send(new ReceiveStockCommand("NEW-PHONE", 10));
        await RunTheDaemonUntilCaughtUp();
        await using (var session = Store.LightweightSession())
        {
            // A bug in yesterday's projection left a wrong number behind.
            session.Store(new StockActivityView("NEW-PHONE", 999, 0, 0, 0, 0, 0, 1, DateTimeOffset.UnixEpoch));
            await session.SaveChangesAsync(Ct);
        }

        var progress = await InScope(sp => sp.GetRequiredService<IDispatcher>().SendAsync(new RebuildStockActivityCommand(), Ct));

        (await Load<StockActivityView>("NEW-PHONE")).ShouldNotBeNull().Received.ShouldBe(10);
        (await Load<StockActivityView>("IP16-128")).ShouldNotBeNull().Received.ShouldBe(50);   // the demo stock too
        progress.Behind.ShouldBe(0);
    }

    [Fact]
    public async Task Prepare_rebuilds_the_inline_view_of_a_database_that_has_events_but_no_views()
    {
        // A Lab 32 database: streams, but StockLevelView did not exist then.
        await Store.Advanced.Clean.DeleteDocumentsByTypeAsync(typeof(StockLevelView), Ct);
        (await Load<StockLevelView>("IP16-128")).ShouldBeNull();

        await _services.PrepareInventoryStoreAsync(Ct);

        (await Load<StockLevelView>("IP16-128")).ShouldNotBeNull().OnHand.ShouldBe(50);
        (await InScope(sp => sp.GetRequiredService<IStockReadModel>().GetLevelsAsync(["IP16-PRO-1TB"], Ct)))
            .ShouldHaveSingleItem().Available.ShouldBe(2);
    }

    [Fact]
    public async Task The_stock_levels_Ordering_reads_come_from_the_inline_view_and_match_the_stream()
    {
        await Send(new ReceiveStockCommand("NEW-PHONE", 10));
        await Send(new AdjustStockCommand("NEW-PHONE", -1, AdjustmentReason.Damaged));

        var level = (await InScope(sp => sp.GetRequiredService<IStockReadModel>().GetLevelsAsync(["NEW-PHONE"], Ct))).Single();
        await using var session = Store.QuerySession();
        var state = await session.Events.FetchStreamStateAsync("NEW-PHONE", Ct);

        (level.OnHand, level.Available).ShouldBe((9, 9));
        (await Load<StockLevelView>("NEW-PHONE"))!.Version.ShouldBe(state!.Version);
    }
}
