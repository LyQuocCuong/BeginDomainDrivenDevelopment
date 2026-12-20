using Microsoft.Extensions.Hosting;
using ShopFlow.Inventory.Application;

namespace ShopFlow.Inventory.Infrastructure;

/// <summary>
/// Lab 33 — the ASYNC projection of the fast tests: a tiny "daemon" that reads the events after its CHECKPOINT, in
/// batches, projects them into its own views, then moves the checkpoint. Like a projection into another store (a
/// search index, a reporting database), the views and the checkpoint are saved in TWO steps: a crash between them
/// means the batch is read again — at-least-once — and only an IDEMPOTENT projection survives that unharmed.
/// </summary>
public sealed class InMemoryProjectionDaemon(InMemoryEventStreams streams)
{
    private readonly SemaphoreSlim _running = new(1, 1);
    private readonly Dictionary<string, StockActivityView> _views = [];
    private long _checkpoint;

    /// <summary>Events read per batch (small in tests, to make batches visible).</summary>
    public int BatchSize { get; set; } = 100;

    /// <summary>Test hook: return true to "crash" after a batch's views were saved, before its checkpoint was.</summary>
    public Func<bool>? CrashBeforeCheckpoint { get; set; }

    public long Checkpoint
    {
        get { lock (_views) return _checkpoint; }
    }

    public IReadOnlyList<StockActivityView> Views
    {
        get { lock (_views) return _views.Values.ToList(); }
    }

    /// <summary>Projects everything written so far. Returns the number of events read (re-reads included).</summary>
    public async Task<int> CatchUpAsync(CancellationToken ct = default)
    {
        await _running.WaitAsync(ct);
        try
        {
            var read = 0;
            while (streams.After(Checkpoint, BatchSize) is { Count: > 0 } batch)
            {
                ct.ThrowIfCancellationRequested();
                read += batch.Count;
                lock (_views)
                    foreach (var (sku, recorded) in batch)
                        _views[sku] = StockActivityProjection.Evolve(_views.GetValueOrDefault(sku), sku, recorded.ToProjected());

                if (CrashBeforeCheckpoint?.Invoke() == true)
                    throw new ProjectionDaemonCrashedException();   // the views moved, the checkpoint did not

                lock (_views) _checkpoint = batch[^1].Event.Position;
            }
            return read;
        }
        finally
        {
            _running.Release();
        }
    }

    /// <summary>A REBUILD: forget the views and the checkpoint, then project every event again from the first.</summary>
    public async Task RebuildAsync(CancellationToken ct = default)
    {
        await _running.WaitAsync(ct);
        try
        {
            lock (_views)
            {
                _views.Clear();
                _checkpoint = 0;
            }
        }
        finally
        {
            _running.Release();
        }
        await CatchUpAsync(ct);
    }
}

public sealed class ProjectionDaemonCrashedException() : Exception("The projection daemon stopped before saving its checkpoint.");

/// <summary>Runs the in-memory daemon in a host (the API without a database): a moment after each write, like Marten's.</summary>
internal sealed class InMemoryProjectionDaemonService(InMemoryProjectionDaemon daemon) : BackgroundService
{
    public static readonly TimeSpan PollingInterval = TimeSpan.FromMilliseconds(100);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollingInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await daemon.CatchUpAsync(stoppingToken);
            }
            catch (ProjectionDaemonCrashedException)
            {
                // Next tick resumes from the checkpoint — the batch is read again.
            }
        }
    }
}

internal sealed class InMemoryStockLevelViews(InMemoryEventStreams streams) : IStockLevelViews
{
    public Task<IReadOnlyList<StockLevelView>> GetAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<StockLevelView>>(
            streams.Levels.Where(l => skus.Contains(l.Id, StringComparer.OrdinalIgnoreCase)).ToList());

    public Task<IReadOnlyList<StockLevelView>> ListAsync(CancellationToken ct = default) =>
        Task.FromResult(streams.Levels);
}

internal sealed class InMemoryStockActivityViews(InMemoryProjectionDaemon daemon, InMemoryEventStreams streams) : IStockActivityViews
{
    public Task<IReadOnlyList<StockActivityView>> ListAsync(CancellationToken ct = default) => Task.FromResult(daemon.Views);

    public Task<ProjectionProgress> ProgressAsync(CancellationToken ct = default) =>
        Task.FromResult(new ProjectionProgress(daemon.Checkpoint, streams.LatestPosition));

    public Task RebuildAsync(CancellationToken ct = default) => daemon.RebuildAsync(ct);
}
