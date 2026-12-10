namespace ShopFlow.Inventory.Contracts;

/// <summary>
/// Published Language: how Inventory tells other contexts how many units of a SKU can be promised.
/// Rules for the Inventory team: never rename or remove a field of V1; add a V2 side by side and announce it.
/// </summary>
public sealed record StockAvailabilityV1(string Sku, int AvailableQuantity);

/// <summary>Open Host Service offered by Inventory to every downstream context.</summary>
public interface IStockAvailability
{
    /// <returns>The availability, or null when Inventory does not know the SKU.</returns>
    StockAvailabilityV1? GetAvailability(string sku);
}
