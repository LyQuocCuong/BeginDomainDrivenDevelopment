using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Domain.Ordering;

/// <summary>A line of an order — itself a value object: no identity, replaced (not mutated) when it changes.</summary>
public sealed record OrderLine(Sku Sku, Quantity Quantity, Money UnitPrice)
{
    // Lab 16 — a deliberate persistence concession: EF Core cannot pass a COMPLEX property (UnitPrice) to a constructor,
    // so it needs a parameterless one and fills the properties itself. Private: domain code can never call it.
    private OrderLine() : this(null!, null!, null!) { }

    public Money LineTotal => UnitPrice * Quantity.Value;

    public OrderLine Increase(Quantity extra) => this with { Quantity = Quantity.Add(extra) };
}
