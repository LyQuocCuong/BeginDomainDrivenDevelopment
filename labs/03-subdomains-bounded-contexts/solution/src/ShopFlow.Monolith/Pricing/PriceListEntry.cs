using ShopFlow.SharedKernel;

namespace ShopFlow.Pricing;

/// <summary>
/// Pricing's view of a product: what we CHARGE for it. Whether an item is "bulky" is a pricing decision
/// owned by Marketing, not something derived from Shipping's weight (the root cause of SF-1004).
/// </summary>
public sealed class PriceListEntry(Sku sku, decimal listPrice)
{
    public Sku Sku { get; } = sku;
    public decimal ListPrice { get; private set; } = listPrice;
    public decimal? SalePrice { get; private set; }
    public decimal BulkySurcharge { get; private set; }

    public decimal CurrentPrice => (SalePrice ?? ListPrice) + BulkySurcharge;

    public void PutOnSale(decimal salePrice)
    {
        if (salePrice >= ListPrice)
            throw new InvalidOperationException("A sale price must be lower than the list price.");
        SalePrice = salePrice;
    }

    public void EndSale() => SalePrice = null;

    public void ChargeBulkySurcharge(decimal surcharge) => BulkySurcharge = surcharge;
}
