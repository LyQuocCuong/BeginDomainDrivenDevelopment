using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>A line of an order — itself a value object: no identity, replaced (not mutated) when it changes.</summary>
public sealed record OrderLine(Sku Sku, Quantity Quantity, Money UnitPrice)
{
    public Money LineTotal => UnitPrice * Quantity.Value;

    public OrderLine Increase(Quantity extra) => this with { Quantity = Quantity.Add(extra) };
}
