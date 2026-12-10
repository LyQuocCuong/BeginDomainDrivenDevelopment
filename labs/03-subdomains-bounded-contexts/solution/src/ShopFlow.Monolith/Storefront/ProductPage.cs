using ShopFlow.Inventory;
using ShopFlow.Pricing;

namespace ShopFlow.Storefront;

/// <summary>
/// The product page needs data from three contexts. Instead of making Catalog depend on Pricing and Inventory,
/// a separate composition layer (UI/API composition) reads each context and assembles the view.
/// </summary>
public sealed record ProductPage(string Sku, string Name, string Description, decimal Price, bool InStock)
{
    public static ProductPage Compose(Catalog.Product product, PriceListEntry price, StockItem stock)
    {
        if (product.Sku != price.Sku || product.Sku != stock.Sku)
            throw new ArgumentException("All parts of a product page must refer to the same SKU.");

        return new ProductPage(product.Sku.Value, product.Name, product.Description, price.CurrentPrice, stock.Available > 0);
    }
}
