using ShopFlow.Domain.Common;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>Current selling prices of some SKUs, as given by the catalog at checkout time (value object).</summary>
public sealed class PriceList
{
    private readonly IReadOnlyDictionary<Sku, Money> _prices;

    public PriceList(IEnumerable<KeyValuePair<Sku, Money>> prices) => _prices = new Dictionary<Sku, Money>(prices);

    // TODO Lab 11: the price of the SKU, or a DomainException "{sku} is no longer sold."
    public Money PriceOf(Sku sku) => throw new NotImplementedException("TODO Lab 11");
}
