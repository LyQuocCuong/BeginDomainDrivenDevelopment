namespace ShopFlow.Catalog.Contracts;

/// <summary>
/// Lab 27: what other modules may ask the Catalog module. Ordering translates these primitives into its own
/// PriceList/Money (CatalogModulePrices) — the Catalog's model never leaks into Ordering's domain.
/// </summary>
public interface ICatalogModule
{
    /// <summary>Today's prices of the given SKUs; a SKU that is not for sale is simply absent.</summary>
    Task<IReadOnlyList<CatalogPrice>> GetCurrentPricesAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default);
}

public sealed record CatalogPrice(string Sku, decimal Amount, string Currency);
