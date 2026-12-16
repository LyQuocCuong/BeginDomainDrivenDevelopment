using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ShopFlow.BuildingBlocks.Application;

/// <summary>
/// Lab 28 — runs a module's <see cref="OutboxProcessor{TStore}"/> every <see cref="OutboxOptions.PollingInterval"/>,
/// in a fresh DI scope each time (its own DbContext). Polling is simple and robust; the price is latency (up to one
/// interval) and a query every tick. Lab 29 hands this job to Wolverine (durable outbox + RabbitMQ).
/// Only ONE instance should poll a given outbox: two would publish the same message twice (still correct thanks to
/// the inbox, but wasteful) — at scale use <c>SELECT … FOR UPDATE SKIP LOCKED</c> or a leader.
/// </summary>
public sealed class OutboxBackgroundService<TStore>(
    IServiceScopeFactory scopes, OutboxOptions options, ILogger<OutboxBackgroundService<TStore>> logger) : BackgroundService
    where TStore : IOutboxStore
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.PollingInterval);
        try
        {
            do
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<OutboxProcessor<TStore>>().ProcessPendingAsync(stoppingToken);
                }
                catch (Exception error) when (error is not OperationCanceledException)
                {
                    // The database may be down for a moment: log, and try again at the next tick. Nothing is lost.
                    logger.LogError(error, "Polling the {Store} outbox failed", typeof(TStore).Name);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The host is stopping: pending messages stay in the table and are published after the restart.
        }
    }
}
