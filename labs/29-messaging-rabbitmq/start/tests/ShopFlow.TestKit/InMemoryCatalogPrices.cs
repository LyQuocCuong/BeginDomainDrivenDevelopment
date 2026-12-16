using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.TestKit;

/// <summary>
/// Test double of Ordering's ICatalogPrices port (Lab 27 moved it here: production now asks the Catalog MODULE through
/// CatalogModulePrices). Tests set or remove prices directly.
/// </summary>
public sealed class InMemoryCatalogPrices : ICatalogPrices
{
    private readonly Dictionary<Sku, Money> _prices = new()
    {
        [new Sku("IP16-128")] = Money.Vnd(25_000_000m),
        [new Sku("APP-PRO2")] = Money.Vnd(5_000_000m),
        [new Sku("CASE-01")] = Money.Vnd(150_000m),
    };

    public void SetPrice(Sku sku, Money price) => _prices[sku] = price;

    public void Discontinue(Sku sku) => _prices.Remove(sku);

    public Task<PriceList> GetCurrentPricesAsync(IEnumerable<Sku> skus, CancellationToken ct = default) =>
        Task.FromResult(new PriceList(skus.Where(_prices.ContainsKey).Select(s => KeyValuePair.Create(s, _prices[s]))));
}
