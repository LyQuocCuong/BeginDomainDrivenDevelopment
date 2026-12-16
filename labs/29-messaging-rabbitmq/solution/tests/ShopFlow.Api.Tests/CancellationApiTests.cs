using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ShopFlow.Ordering.Infrastructure.Persistence;

namespace ShopFlow.Api.Tests;

/// <summary>Lab 26: two doors to the same rule — the customer's own route and the back-office route.</summary>
public class CancellationApiTests(ShopFlowApi api) : IClassFixture<ShopFlowApi>
{
    private readonly HttpClient _client = api.CreateClient();
    private static readonly Guid Regular = DemoCustomers.Regular.Value;
    private static readonly Guid Gold = DemoCustomers.Gold.Value;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Guid> OrderOf(Guid customerId)
    {
        var response = await _client.PostAsJsonAsync("/api/v1/orders",
            new { customerId, lines = new[] { new { sku = "CASE-01", quantity = 1, unitPrice = 150_000 } } }, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task A_customer_cancels_her_own_order_on_her_own_route()
    {
        var id = await OrderOf(Regular);

        (await _client.PostAsJsonAsync($"/api/v1/customers/{Regular}/orders/{id}/cancel", new { reason = "Ordered twice" }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Another_customers_order_is_a_404_not_a_403()
    {
        var id = await OrderOf(Gold);

        var response = await _client.PostAsync($"/api/v1/customers/{Regular}/orders/{id}/cancel", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);   // no hint that the order exists
    }

    [Fact]
    public async Task Support_must_say_who_they_are_and_why()
    {
        var id = await OrderOf(Regular);

        var anonymous = await _client.PostAsync($"/api/v1/orders/{id}/cancel", null, Ct);
        anonymous.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var noReason = await _client.PostAsJsonAsync($"/api/v1/orders/{id}/cancel", new { agentId = "agent-07" }, Ct);
        noReason.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await noReason.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString().ShouldBe("order.reason_required");

        (await _client.PostAsJsonAsync($"/api/v1/orders/{id}/cancel", new { agentId = "agent-07", reason = "Customer called" }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }
}
