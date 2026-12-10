using ShopFlow.Common;

namespace ShopFlow.Pricing;

public static class PriceCalculator
{
    public const decimal BulkySurcharge = 50_000m;

    // "Bulky" items (> 20 kg) cost more to handle, so marketing added a surcharge to the selling price.
    public static decimal CurrentPrice(Product product)
    {
        var price = product.SalePrice ?? product.ListPrice;
        if (product.WeightKg > 20) price += BulkySurcharge;
        return price;
    }
}
