using ShopFlow.Catalog;
using ShopFlow.Common;

namespace ShopFlow.Monolith.Tests;

// Characterization of SF-1004: documents the coupling we want to remove.
// TODO Lab 03: delete this file once each context has its own model (the bug becomes impossible to write).
public class ProductCouplingTests
{
    [Fact]
    public void Shipping_switching_to_packed_weight_changes_the_price_on_the_product_page()
    {
        var tv = new Product { Sku = "TV-55-OLED", Name = "55\" OLED TV", ListPrice = 20_000_000m, OnHand = 5, WeightKg = 19.5 };
        var priceBefore = ProductPageService.Build(tv).Price;

        tv.WeightKg = 21.0; // SF-0987: Shipping now stores the packed weight (box included)

        ProductPageService.Build(tv).Price.ShouldBe(priceBefore + 50_000m);
    }
}
