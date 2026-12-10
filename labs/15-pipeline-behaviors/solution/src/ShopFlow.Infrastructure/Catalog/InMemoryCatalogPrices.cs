using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Infrastructure.Catalog;

/// <summary>Adapter standing in for the Catalog/Pricing context (Lab 04 would call its published contract).</summary>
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
