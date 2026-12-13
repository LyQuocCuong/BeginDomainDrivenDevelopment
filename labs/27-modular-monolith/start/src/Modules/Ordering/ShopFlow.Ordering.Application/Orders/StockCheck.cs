using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Application.Orders;

/// <summary>
/// Lab 27: Ordering asks the Inventory MODULE — synchronously, through its public contract — whether the lines can be
/// served. It never reads Inventory's tables. The answer is ADVISORY: the stock is only held when Inventory reacts to
/// OrderPlacedIntegrationEvent, a moment later (two buyers of the last unit can both pass this check — Lab 31).
/// </summary>
internal static class StockCheck
{
    public static async Task<Result> EnsureInStockAsync(this IInventoryModule inventory, Order order, CancellationToken ct)
    {
        // TODO Lab 27: ask the Inventory MODULE (its public contract, never its tables) for the shortages of the
        // order's lines; the first shortage → OrderErrors.OutOfStock(sku, requested, available).
        await Task.CompletedTask;
        _ = (inventory, order, ct);
        return Result.Success();
    }
}
