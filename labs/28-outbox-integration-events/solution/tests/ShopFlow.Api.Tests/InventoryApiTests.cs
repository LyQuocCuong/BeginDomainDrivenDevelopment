using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ShopFlow.Ordering.Infrastructure.Persistence;

namespace ShopFlow.Api.Tests;

/// <summary>
/// Lab 27 — one deployable, several modules: the warehouse API (Inventory) and the order API (Ordering) run in the same
/// process, and an order placed through one changes what the other reports. Its own fixture: the stock is changed here.
/// </summary>
public class InventoryApiTests(ShopFlowApi api) : IClassFixture<ShopFlowApi>
{
    private readonly HttpClient _client = api.CreateClient();
    private static readonly Guid Gold = DemoCustomers.Gold.Value;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<JsonElement> Stock(string sku) => _client.GetFromJsonAsync<JsonElement>($"/api/v1/inventory/{sku}", Ct);

    private Task<HttpResponseMessage> Order(string sku, int quantity, decimal unitPrice) =>
        _client.PostAsJsonAsync("/api/v1/orders", new { customerId = Gold, lines = new[] { new { sku, quantity, unitPrice } } }, Ct);

    [Fact]
    public async Task The_warehouse_reports_the_stock_of_a_SKU()
    {
        var stock = await Stock("ip16-128");   // the other tests of this class never touch IP16-128

        stock.GetProperty("sku").GetString().ShouldBe("IP16-128");
        stock.GetProperty("onHand").GetInt32().ShouldBe(50);
        stock.GetProperty("available").GetInt32().ShouldBe(50);
    }

    [Fact]
    public async Task An_unknown_SKU_is_a_404_problem()
    {
        var response = await _client.GetAsync("/api/v1/inventory/NO-SUCH-SKU", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString().ShouldBe("inventory.unknown_sku");
    }

    [Fact]
    public async Task Ordering_more_than_the_stock_is_a_409_until_the_warehouse_receives_goods()
    {
        var refused = await Order("IP16-PRO-1TB", 3, 45_000_000m);
        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await refused.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString().ShouldBe("order.out_of_stock");

        (await _client.PostAsJsonAsync("/api/v1/inventory/IP16-PRO-1TB/receipts", new { quantity = 5 }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await Order("IP16-PRO-1TB", 3, 45_000_000m)).StatusCode.ShouldBe(HttpStatusCode.Created);
        // Lab 28: Inventory reacts when the outbox relay publishes Ordering's event — a moment after the 201.
        var stock = await Eventually.Until(() => Stock("IP16-PRO-1TB"), s => s.GetProperty("reserved").GetInt32() == 3);
        stock.GetProperty("onHand").GetInt32().ShouldBe(7);
        stock.GetProperty("reserved").GetInt32().ShouldBe(3);   // held by Inventory, reacting to Ordering's event
    }

    [Fact]
    public async Task Receiving_zero_units_is_a_400_validation_problem() =>
        (await _client.PostAsJsonAsync("/api/v1/inventory/CASE-01/receipts", new { quantity = 0 }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
}
