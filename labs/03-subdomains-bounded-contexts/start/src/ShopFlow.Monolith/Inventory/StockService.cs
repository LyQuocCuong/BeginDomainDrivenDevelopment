using ShopFlow.Common;

namespace ShopFlow.Inventory;

public static class StockService
{
    public static int Available(Product product) => product.OnHand - product.Reserved;

    public static void Reserve(Product product, int quantity)
    {
        if (quantity > Available(product))
            throw new InvalidOperationException($"Only {Available(product)} units of {product.Sku} available.");
        product.Reserved += quantity;
    }
}
