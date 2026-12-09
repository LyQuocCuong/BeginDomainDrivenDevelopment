namespace ShopFlow.Ordering;

/// <summary>One line of an order: a SKU, a quantity and the unit price agreed at checkout.</summary>
public sealed record OrderLine(string Sku, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}
