using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ShopFlow.Ordering.Infrastructure.Persistence;

namespace ShopFlow.Api.Tests;

/// <summary>Lab 37: a marketplace's file over HTTP — accepted first, turned into orders afterwards.</summary>
public class BulkApiTests(ShopFlowApi api) : IClassFixture<ShopFlowApi>
{
    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object Order(string orderNo, string buyerEmail = "buyer@example.com") =>
        new { orderNo, buyerEmail, lines = new[] { new { sku = "CASE-01", quantity = 1, unitPrice = 120_000 } } };

    [Fact]
    public async Task A_file_is_accepted_processed_and_reported()
    {
        var accepted = await _client.PostAsJsonAsync("/api/v1/orders/imports", new
        {
            marketplace = "chomay", customerId = DemoCustomers.Gold.Value,
            orders = new[] { Order("CM-1"), Order("CM-2"), Order("CM-1"), Order("CM-3", "no e-mail") },
        }, Ct);
        accepted.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var location = accepted.Headers.Location.ShouldNotBeNull();
        (await _client.GetFromJsonAsync<JsonElement>(location, Ct)).GetProperty("pending").GetInt32().ShouldBe(4);

        var processed = await _client.PostAsync($"{location}/process", null, Ct);

        processed.StatusCode.ShouldBe(HttpStatusCode.OK);
        var report = await _client.GetFromJsonAsync<JsonElement>(location, Ct);
        (report.GetProperty("imported").GetInt32(), report.GetProperty("duplicates").GetInt32(), report.GetProperty("pending").GetInt32())
            .ShouldBe((2, 1, 0));
        report.GetProperty("rejected")[0].GetProperty("problem").GetString().ShouldBe("marketplace.invalid_email");
    }

    [Fact]
    public async Task A_file_without_orders_is_refused_as_a_whole() =>
        (await _client.PostAsJsonAsync("/api/v1/orders/imports", new { marketplace = "chomay", customerId = DemoCustomers.Gold.Value }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    [Fact]
    public async Task An_unknown_import_is_a_404() =>
        (await _client.PostAsync($"/api/v1/orders/imports/{Guid.NewGuid()}/process", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
}
