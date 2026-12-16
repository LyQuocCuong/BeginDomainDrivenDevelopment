using Microsoft.Extensions.Logging;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Domain;
using ShopFlow.Ordering.Contracts;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Application;

// Lab 27: Inventory LISTENS to Ordering through Ordering's public integration events (ShopFlow.Ordering.Contracts).
// Ordering does not know these handlers exist — it only publishes facts. Each runs in its own DI scope and commits in
// Inventory's own transaction, AFTER the order was committed: the two modules are eventually consistent.
// Lab 28: the events now come from Ordering's OUTBOX — at least once, so sometimes twice. Each handler starts at the
// INBOX: an event it already handled is skipped. Reserve/Release are also idempotent by themselves, but not across
// events: OrderPlaced delivered AGAIN after OrderCancelled would reserve stock for a cancelled order.
// Lab 29: Wolverine delivers them from RabbitMQ (queue inventory.ordering-events). Its durable inbox drops a copy with
// the SAME envelope id; OUR inbox is still needed: the handler commits, then Wolverine marks the envelope handled — a
// crash in between, an ack lost by RabbitMQ, or a dead letter replayed by hand all deliver the same EVENT again.

/// <summary>An order was placed → hold its stock. All lines or none (one Inventory transaction).</summary>
public sealed class ReserveStockWhenOrderPlaced(
    IStockItemRepository stock, IInventoryInbox inbox, IInventoryUnitOfWork unitOfWork,
    ILogger<ReserveStockWhenOrderPlaced>? logger = null)
    : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
{
    public async Task HandleAsync(OrderPlacedIntegrationEvent placed, CancellationToken ct = default)
    {
        if (!await inbox.TryStartAsync(placed.EventId, nameof(ReserveStockWhenOrderPlaced), ct))
            return;   // a redelivery: already handled

        var items = (await stock.FindManyAsync(placed.Items.Select(i => new Sku(i.Sku)).ToList(), ct))
            .ToDictionary(i => i.Sku);

        // Check EVERY line first, then hold them all: one missing SKU means nothing is held.
        foreach (var line in placed.Items)
        {
            var possible = items.TryGetValue(new Sku(line.Sku), out var item)
                ? item.CanReserve(placed.OrderId, new Quantity(line.Quantity))
                : InventoryErrors.UnknownSku(line.Sku);

            if (possible.IsFailure)
            {
                // Someone bought the last units between Ordering's availability check and this reservation.
                // Lab 31 turns this into a saga that cancels or back-orders the order; today it is only logged.
                logger?.LogWarning("Order {OrderId} could not be reserved: {Error}", placed.OrderId, possible.Error.Message);
                await unitOfWork.SaveChangesAsync(ct);   // still record the event as handled: retrying cannot help
                return;
            }
        }

        foreach (var line in placed.Items)
            items[new Sku(line.Sku)].Reserve(placed.OrderId, new Quantity(line.Quantity));

        await unitOfWork.SaveChangesAsync(ct);
    }
}

/// <summary>An order was cancelled → give its stock back. Safe to receive twice, or for an order never reserved.</summary>
public sealed class ReleaseStockWhenOrderCancelled(IStockItemRepository stock, IInventoryInbox inbox, IInventoryUnitOfWork unitOfWork)
    : IIntegrationEventHandler<OrderCancelledIntegrationEvent>
{
    public async Task HandleAsync(OrderCancelledIntegrationEvent cancelled, CancellationToken ct = default)
    {
        if (!await inbox.TryStartAsync(cancelled.EventId, nameof(ReleaseStockWhenOrderCancelled), ct))
            return;

        foreach (var item in await stock.FindManyAsync(cancelled.Items.Select(i => new Sku(i.Sku)).ToList(), ct))
            item.Release(cancelled.OrderId);

        await unitOfWork.SaveChangesAsync(ct);
    }
}
