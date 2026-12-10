using ShopFlow.Common;
using ShopFlow.Inventory;
using ShopFlow.Pricing;

namespace ShopFlow.Catalog;

public record ProductPage(string Sku, string Name, string Description, decimal Price, bool InStock);

// The product page shows marketing content, the price and "in stock" — so Catalog calls Pricing and Inventory directly.
public static class ProductPageService
{
    public static ProductPage Build(Product product) => new(
        product.Sku,
        product.Name,
        product.Description,
        PriceCalculator.CurrentPrice(product),
        StockService.Available(product) > 0);
}
