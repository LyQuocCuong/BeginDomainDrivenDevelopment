using Microsoft.Extensions.Logging;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Domain;
using ShopFlow.Ordering.Contracts;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Application;

// Lab 27: Inventory LISTENS to Ordering through Ordering's public integration events (ShopFlow.Ordering.Contracts).
// Ordering does not know these handlers exist — it only publishes facts. Each runs in its own DI scope and commits in
// Inventory's own transaction, AFTER the order was committed: the two modules are eventually consistent.

/// <summary>An order was placed → hold its stock. All lines or none (one Inventory transaction).</summary>
public sealed class ReserveStockWhenOrderPlaced(
    IStockItemRepository stock, IInventoryUnitOfWork unitOfWork, ILogger<ReserveStockWhenOrderPlaced>? logger = null)
    : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
{
    public async Task HandleAsync(OrderPlacedIntegrationEvent placed, CancellationToken ct = default)
    {
        // TODO Lab 27: hold the stock of every line for placed.OrderId — ALL OR NOTHING:
        //   1. load the stock items of the SKUs (one query: stock.FindManyAsync),
        //   2. check every line with StockItem.CanReserve (unknown SKU → InventoryErrors.UnknownSku); on the first
        //      failure log a warning and return WITHOUT saving,
        //   3. then Reserve every line.
        await Task.CompletedTask;
        _ = logger;

        await unitOfWork.SaveChangesAsync(ct);
    }
}

/// <summary>An order was cancelled → give its stock back. Safe to receive twice, or for an order never reserved.</summary>
public sealed class ReleaseStockWhenOrderCancelled(IStockItemRepository stock, IInventoryUnitOfWork unitOfWork)
    : IIntegrationEventHandler<OrderCancelledIntegrationEvent>
{
    public async Task HandleAsync(OrderCancelledIntegrationEvent cancelled, CancellationToken ct = default)
    {
        // TODO Lab 27: release what cancelled.OrderId held on each SKU (StockItem.Release is already idempotent).
        await Task.CompletedTask;

        await unitOfWork.SaveChangesAsync(ct);
    }
}
