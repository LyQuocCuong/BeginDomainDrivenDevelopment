using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ShopFlow.Microservices.Tests;

internal static class Journeys
{
    // Seeded by Ordering's migrations (DemoCustomers).
    public const string Regular = "0193f0aa-0000-7000-8000-000000000001";
    public const string Gold = "0193f0aa-0000-7000-8000-000000000002";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task<HttpResponseMessage> PlaceOrderAsync(this HttpClient api, string customerId, string sku, int quantity) =>
        await api.PostAsJsonAsync("/api/v1/orders",
            new { customerId, lines = new[] { new { sku, quantity, unitPrice = 150_000m } } }, Ct);

    public static async Task<JsonElement> StockAsync(this HttpClient inventory, string sku) =>
        await inventory.GetFromJsonAsync<JsonElement>($"/api/v1/inventory/{sku}", Ct);

    public static async Task<int> ReservedAsync(this HttpClient inventory, string sku) =>
        (await inventory.StockAsync(sku)).GetProperty("reserved").GetInt32();

    /// <summary>Messages travel between processes now: poll until the state shows up (never a fixed delay).</summary>
    public static async Task<T> EventuallyAsync<T>(Func<Task<T>> probe, Func<T, bool> done, TimeSpan? timeout = null)
    {
        var deadline = DateTimeOffset.UtcNow + (timeout ?? TimeSpan.FromSeconds(30));
        while (true)
        {
            var value = await probe();
            if (done(value) || DateTimeOffset.UtcNow > deadline) return value;
            await Task.Delay(100, Ct);
        }
    }
}

[Trait("Category", "Integration")]
public sealed class TwoServicesTests(TwoServices shopFlow) : IClassFixture<TwoServices>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_order_placed_in_the_API_is_reserved_by_the_Inventory_service_through_RabbitMQ()
    {
        var api = shopFlow.Api.CreateClient();
        var inventory = shopFlow.Inventory.CreateClient();
        var before = await inventory.ReservedAsync("APP-PRO2");
        var checks = shopFlow.Network.Calls;

        (await api.PlaceOrderAsync(Journeys.Gold, "APP-PRO2", 2)).StatusCode.ShouldBe(HttpStatusCode.Created);

        shopFlow.Network.Calls.ShouldBe(checks + 1);   // the advisory stock check went over HTTP
        (await Journeys.EventuallyAsync(() => inventory.ReservedAsync("APP-PRO2"), r => r == before + 2)).ShouldBe(before + 2);
    }

    [Fact]
    public async Task The_stock_check_over_HTTP_still_refuses_what_is_clearly_not_there()
    {
        var response = await shopFlow.Api.CreateClient().PlaceOrderAsync(Journeys.Gold, "IP16-PRO-1TB", 50);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString().ShouldBe("order.out_of_stock");
    }

    [Fact]
    public async Task Each_service_has_its_own_database()
    {
        (await shopFlow.SchemasOfAsync(shopFlow.OrderingDatabase)).ShouldNotContain("inventory");
        (await shopFlow.SchemasOfAsync(shopFlow.InventoryDatabase)).ShouldNotContain("ordering");
        (await shopFlow.SchemasOfAsync(shopFlow.InventoryDatabase)).ShouldContain("inventory");
    }

    [Fact]
    public async Task The_API_no_longer_serves_the_inventory_endpoints()
    {
        (await shopFlow.Api.CreateClient().GetAsync("/api/v1/inventory/CASE-01", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}

[Trait("Category", "Integration")]
public sealed class InventoryDowntimeTests(TwoServices shopFlow) : IClassFixture<TwoServices>
{
    [Fact]
    public async Task While_Inventory_is_down_the_checkout_still_takes_orders_and_the_reservation_waits_in_the_queue()
    {
        var api = shopFlow.Api.CreateClient();
        var before = await shopFlow.Inventory.CreateClient().ReservedAsync("CASE-01");

        await shopFlow.RestartInventoryAsync(whileItIsDown: async () =>
        {
            // No HTTP answer, no consumer on inventory.commands: the order is still taken (the check fails open) and
            // its ReserveStock waits in RabbitMQ — durable — for Inventory to come back.
            (await api.PlaceOrderAsync(Journeys.Regular, "CASE-01", 3)).StatusCode.ShouldBe(HttpStatusCode.Created);
        });

        var inventory = shopFlow.Inventory.CreateClient();
        (await Journeys.EventuallyAsync(() => inventory.ReservedAsync("CASE-01"), r => r == before + 3)).ShouldBe(before + 3);
    }
}
