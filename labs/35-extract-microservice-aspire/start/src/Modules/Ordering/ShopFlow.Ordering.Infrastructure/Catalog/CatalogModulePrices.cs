using ShopFlow.Catalog.Contracts;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Catalog;

/// <summary>
/// Lab 27: Ordering's adapter to the Catalog MODULE. Synchronous, in-process call through the Catalog's public contract,
/// then a translation of its primitives into Ordering's own model (PriceList of Sku → Money). If Catalog renames a table
/// or moves to another database, only Catalog changes — this class keeps compiling against ICatalogModule.
/// </summary>
public sealed class CatalogModulePrices(ICatalogModule catalog) : ICatalogPrices
{
    public async Task<PriceList> GetCurrentPricesAsync(IEnumerable<Sku> skus, CancellationToken ct = default)
    {
        var wanted = skus.ToList();
        var prices = await catalog.GetCurrentPricesAsync(wanted.Select(s => s.Value).ToList(), ct);
        return new PriceList(prices.Select(p =>
            KeyValuePair.Create(new Sku(p.Sku), new Money(p.Amount, Currency.FromCode(p.Currency)))));
    }
}
