using System.Net.Http.Json;

namespace ShopFlow.Legacy.Tests;

/// <summary>
/// Characterization tests (Michael Feathers): they pin down what the legacy system DOES today,
/// bugs included, so we notice every behaviour change while refactoring (Lab 34 – Strangler Fig).
/// Each test states the correct business rule in its comment.
/// When a bug gets fixed on purpose, the matching test is rewritten to assert the correct rule.
/// </summary>
public class CharacterizationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Correct rule (Warehouse, Ms Hoa): "You cannot sell what is not in stock."
    [Fact]
    public async Task SF1001_bug1_placing_an_order_larger_than_stock_is_accepted_and_stock_goes_negative()
    {
        await using var app = new LegacyApp();

        var order = await app.PlaceOrderAsync(LegacyApp.IPhoneId, quantity: 3);

        order.Status.ShouldBe("New");
        (await app.StockOfAsync(LegacyApp.IPhoneId)).ShouldBe(-2);
    }

    // Same rule, second door: the stock check (if anyone adds one to OrdersController) is not here.
    [Fact]
    public async Task SF1001_bug1b_marketplace_import_also_oversells()
    {
        await using var app = new LegacyApp();
        var client = app.CreateClient();

        var response = await client.PostAsJsonAsync("/api/import/marketplace-orders", new[]
        {
            new { externalId = "MKP-1", buyerEmail = "x@example.com", address = "Hanoi", sku = "IP16-128", qty = 2 },
        }, cancellationToken: Ct);

        response.EnsureSuccessStatusCode();
        (await app.StockOfAsync(LegacyApp.IPhoneId)).ShouldBe(-1);
    }

    // Correct rule (Marketing, Mai): "A coupon discounts the merchandise subtotal, never the shipping fee."
    // 1 AirPods = 5,000,000 → -10% = 4,500,000 → + shipping 30,000 = 4,530,000.
    [Fact]
    public async Task SF1001_bug2_coupon_is_also_applied_to_the_shipping_fee()
    {
        await using var app = new LegacyApp();

        var order = await app.PlaceOrderAsync(LegacyApp.AirPodsId, quantity: 1, coupon: "SALE10");

        order.ShippingFee.ShouldBe(30_000m);
        order.Total.ShouldBe(4_527_000m);     // today's behaviour
        order.Total.ShouldNotBe(4_530_000m);  // what Marketing expects
    }

    // Correct rule: "Changing the delivery address never changes the price the customer agreed to
    // (unless the shipping fee changes)."
    [Fact]
    public async Task SF1001_bug2b_changing_the_address_silently_drops_the_coupon_discount()
    {
        await using var app = new LegacyApp();
        var order = await app.PlaceOrderAsync(LegacyApp.AirPodsId, quantity: 1, coupon: "SALE10");

        var response = await app.CreateClient().PutAsJsonAsync(
            $"/api/orders/{order.Id}/address", new { shippingAddress = "99 Nguyen Hue, HCMC" }, cancellationToken: Ct);
        var updated = await response.Content.ReadFromJsonAsync<OrderDto>(cancellationToken: Ct);

        updated!.Total.ShouldBe(5_030_000m); // discount gone, coupon code still on the order
        updated.CouponCode.ShouldBe("SALE10");
    }

    // Correct rule (Warehouse): "A cancelled order must never leave the warehouse."
    // Root cause: OrdersController writes "Canceled", AdminController checks "Cancelled".
    [Fact]
    public async Task SF1001_bug3_a_cancelled_order_can_still_be_shipped()
    {
        await using var app = new LegacyApp();
        var client = app.CreateClient();
        var order = await app.PlaceOrderAsync(LegacyApp.CableId, quantity: 1);

        (await client.PostAsync($"/api/orders/{order.Id}/cancel", null, Ct)).EnsureSuccessStatusCode();
        var ship = await client.PostAsync($"/api/admin/orders/{order.Id}/ship", null, Ct);

        ship.IsSuccessStatusCode.ShouldBeTrue();
        (await ship.Content.ReadFromJsonAsync<OrderDto>(cancellationToken: Ct))!.Status.ShouldBe("Shipped");
    }
}
