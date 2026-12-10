using ShopFlow.Inventory;
using ShopFlow.Pricing;
using ShopFlow.SharedKernel;
using ShopFlow.Shipping;
using ShopFlow.Storefront;

namespace ShopFlow.Monolith.Tests;

public class ContextModelTests
{
    private static readonly Sku Tv = new("tv-55-oled");

    [Fact]
    public void Shipping_reweighing_a_parcel_does_not_change_the_selling_price()
    {
        var price = new PriceListEntry(Tv, 20_000_000m);
        var parcel = new ShippableItem(Tv, packedWeightKg: 19.5, 130, 20, 80);

        parcel.Reweigh(21.0); // SF-0987 again: now it only affects Shipping

        price.CurrentPrice.ShouldBe(20_000_000m);
        ShippingRates.FeeFor(parcel).ShouldBeGreaterThan(ShippingRates.BaseFee);
    }

    [Fact]
    public void Marketing_decides_the_bulky_surcharge_explicitly()
    {
        var price = new PriceListEntry(Tv, 20_000_000m);

        price.ChargeBulkySurcharge(50_000m);

        price.CurrentPrice.ShouldBe(20_050_000m);
    }

    [Fact]
    public void Inventory_cannot_reserve_more_than_is_available()
    {
        var stock = new StockItem(Tv, onHand: 1);

        Should.Throw<InvalidOperationException>(() => stock.Reserve(3));
        stock.Available.ShouldBe(1);
    }

    [Fact]
    public void Shipping_charges_by_volumetric_weight_for_light_but_big_parcels()
    {
        var pillow = new ShippableItem(new Sku("PILLOW"), packedWeightKg: 0.8, 60, 40, 30);

        pillow.ChargeableWeightKg.ShouldBe(12.0);
    }

    [Fact]
    public void The_storefront_composes_the_product_page_from_three_contexts()
    {
        var product = new Catalog.Product(Tv, "55\" OLED TV", "ShopVision", "TV");
        product.Describe("Self-lit pixels.");
        var price = new PriceListEntry(Tv, 20_000_000m);
        price.PutOnSale(18_000_000m);
        var stock = new StockItem(Tv, onHand: 2);

        var page = ProductPage.Compose(product, price, stock);

        page.ShouldBe(new ProductPage("TV-55-OLED", "55\" OLED TV", "Self-lit pixels.", 18_000_000m, InStock: true));
    }

    [Fact]
    public void A_sku_is_normalised_so_contexts_can_correlate_on_it()
    {
        new Sku(" tv-55-oled ").ShouldBe(Tv);
    }
}
