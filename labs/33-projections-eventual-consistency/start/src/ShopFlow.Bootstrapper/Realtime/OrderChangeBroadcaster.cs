using Microsoft.AspNetCore.SignalR;

namespace ShopFlow.Bootstrapper.Realtime;

/// <summary>
/// Lab 33: announces order changes to the open grids. It should send at most one message per <see cref="Window"/>,
/// however many orders changed. Without that, one bulk update of 100 orders is 100 messages, and 100 reloads in EVERY open browser.
/// </summary>
public sealed class OrderChangeBroadcaster(
    OrderChangeFeed feed, IHubContext<OrdersHub, IOrderListClient> hub, TimeProvider clock, ILogger<OrderChangeBroadcaster> logger)
    : BackgroundService
{
    /// <summary>How long changes are collected, counted from the FIRST one: a steady stream cannot postpone the message.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMilliseconds(500);

    /// <summary>More ids than a grid page can show (ListOrdersQuery.MaxPageSize) help nobody: say "just reload".</summary>
    public const int MaxListedOrders = 100;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // TODO Lab 33 (5): this sends ONE message per change: a bulk update of 100 orders = 100 messages, and 100 reloads in
        // every open grid. Announce at most one message per Window, however many orders changed:
        //   - wait for the first change (feed.Reader.WaitToReadAsync), let Window pass (Task.Delay with the clock), then take
        //     everything that has arrived (feed.Reader.TryRead);
        //   - list each order once, and more than MaxListedOrders not at all (OrderIds = null: "just reload").
        // Count the Window from the FIRST change. Waiting for silence would never send anything while orders keep changing.
        _ = clock;   // yours to use
        await foreach (var id in feed.Reader.ReadAllAsync(stoppingToken))
            await AnnounceAsync(new OrderListChange(1, [id]));
    }

    private async Task AnnounceAsync(OrderListChange change)
    {
        try
        {
            await hub.Clients.All.OrdersChanged(change);
        }
        catch (Exception e)
        {
            // An exception that leaves ExecuteAsync stops the whole host (the default). A lost hint is not worth that.
            logger.LogWarning(e, "Could not announce {Count} changed orders", change.Count);
        }
    }
}
