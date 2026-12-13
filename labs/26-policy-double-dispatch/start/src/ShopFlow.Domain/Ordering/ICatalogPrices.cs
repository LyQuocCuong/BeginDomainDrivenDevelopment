using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>Port to the Catalog/Pricing context: today's prices. Prices never come from the client.</summary>
public interface ICatalogPrices
{
    Task<PriceList> GetCurrentPricesAsync(IEnumerable<Sku> skus, CancellationToken ct = default);
}
