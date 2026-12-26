using Microsoft.AspNetCore.SignalR;

namespace ShopFlow.Bootstrapper.Realtime;

/// <summary>
/// Lab 33: announces order changes to the open grids — at most one message per <see cref="Window"/>, however many orders
/// changed. Without it, one bulk update of 100 orders is 100 messages, and 100 reloads in EVERY open browser.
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
        while (await feed.Reader.WaitToReadAsync(stoppingToken))
        {
            await Task.Delay(Window, clock, stoppingToken);

            var changed = new HashSet<Guid>();   // an order that changed three times is one row to refresh
            while (feed.Reader.TryRead(out var id)) changed.Add(id);

            await AnnounceAsync(new OrderListChange(changed.Count, changed.Count <= MaxListedOrders ? [.. changed] : null));
        }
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
