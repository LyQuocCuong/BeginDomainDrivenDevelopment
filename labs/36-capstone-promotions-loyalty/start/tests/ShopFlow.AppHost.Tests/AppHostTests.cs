using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Aspire.Hosting;
using Aspire.Hosting.Testing;

namespace ShopFlow.AppHost.Tests;

/// <summary>
/// Lab 35 — the top of the top of the pyramid: the AppHost as it runs on a developer's machine (PostgreSQL and
/// RabbitMQ containers, the API, the Inventory service, the legacy app), started from a test. One journey only —
/// slow (a minute), but it proves the WIRING: connection strings, service discovery, the broker, the health checks.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AppHostTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(4);

    [Fact]
    public async Task An_order_placed_in_the_API_is_reserved_by_the_Inventory_service()
    {
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Program>(Ct);
        await using var app = await appHost.BuildAsync(Ct);
        await app.StartAsync(Ct).WaitAsync(StartTimeout, Ct);
        await app.ResourceNotifications.WaitForResourceHealthyAsync("api", Ct).WaitAsync(StartTimeout, Ct);

        using var api = app.CreateHttpClient("api");
        using var inventory = app.CreateHttpClient("inventory");
        var before = await ReservedAsync(inventory, "APP-PRO2");

        var placed = await api.PostAsJsonAsync("/api/v1/orders", new
        {
            customerId = "0193f0aa-0000-7000-8000-000000000002",
            lines = new[] { new { sku = "APP-PRO2", quantity = 2, unitPrice = 6_000_000m } },
        }, Ct);
        placed.StatusCode.ShouldBe(HttpStatusCode.Created, await placed.Content.ReadAsStringAsync(Ct));

        var deadline = DateTimeOffset.UtcNow.AddSeconds(60);
        var reserved = before;
        while (reserved != before + 2 && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(250, Ct);
            reserved = await ReservedAsync(inventory, "APP-PRO2");
        }
        reserved.ShouldBe(before + 2);
    }

    private static async Task<int> ReservedAsync(HttpClient inventory, string sku) =>
        (await inventory.GetFromJsonAsync<JsonElement>($"/api/v1/inventory/{sku}", Ct)).GetProperty("reserved").GetInt32();
}
