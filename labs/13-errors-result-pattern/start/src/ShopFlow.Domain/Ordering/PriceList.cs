using ShopFlow.Domain.Common;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>Current selling prices of some SKUs, as given by the catalog at checkout time (value object).</summary>
public sealed class PriceList
{
    private readonly IReadOnlyDictionary<Sku, Money> _prices;

    public PriceList(IEnumerable<KeyValuePair<Sku, Money>> prices) => _prices = new Dictionary<Sku, Money>(prices);

    public Result<Money> PriceOf(Sku sku) =>
        _prices.TryGetValue(sku, out var price) ? price : throw new DomainException(OrderErrors.ProductNotSold(sku).Message); // TODO Lab 13: return the error
}
