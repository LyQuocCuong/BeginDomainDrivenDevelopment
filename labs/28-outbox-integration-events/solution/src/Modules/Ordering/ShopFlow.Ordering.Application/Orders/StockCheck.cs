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
        var shortages = await inventory.FindShortagesAsync(
            order.Lines.Select(line => new RequestedItem(line.Sku.Value, line.Quantity.Value)).ToList(), ct);

        return shortages.FirstOrDefault() is { } shortage
            ? OrderErrors.OutOfStock(shortage.Sku, shortage.Requested, shortage.Available)
            : Result.Success();
    }
}
