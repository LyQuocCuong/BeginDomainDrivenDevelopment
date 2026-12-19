using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Domain.Carts;

/// <summary>An item in a cart. No price: the price is decided at checkout by Pricing (Lab 10), not frozen in the cart.</summary>
public sealed record CartItem(Sku Sku, Quantity Quantity)
{
    public CartItem Increase(Quantity extra) => this with { Quantity = Quantity.Add(extra) };
}
