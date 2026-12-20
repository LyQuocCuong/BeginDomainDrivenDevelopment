using System.Diagnostics;
using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Ordering.Infrastructure.Inventory;

namespace ShopFlow.Microservices.Tests;

/// <summary>
/// Lab 35 — Ordering's client for the Inventory SERVICE: the same <see cref="IInventoryModule"/> as in the monolith,
/// answered over HTTP, protected by a timeout and a circuit breaker, failing OPEN because the check is advisory.
/// </summary>
public sealed class RemoteInventoryTests : IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly Uri Address = new(ApiWithRemoteInventory.InventoryAddress);

    private readonly List<IAsyncDisposable> _disposables = [];

    public async ValueTask DisposeAsync()
    {
        foreach (var disposable in _disposables) await disposable.DisposeAsync();
    }

    private IInventoryModule ClientTo(HttpMessageHandler inventory, RemoteInventoryOptions? options = null)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddRemoteInventory(options ?? new RemoteInventoryOptions(Address));
        services.AddHttpClient(RemoteInventoryRegistration.ClientName).ConfigurePrimaryHttpMessageHandler(() => inventory);
        var provider = services.BuildServiceProvider();
        _disposables.Add(provider);
        return provider.GetRequiredService<IInventoryModule>();
    }

    private IInventoryModule ClientToTheRealService()
    {
        var service = new InventoryService();
        _disposables.Add(service);
        return ClientTo(service.Server.CreateHandler());
    }

    private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    // ---- the CONTRACT: Ordering's client against the real Inventory service ----

    [Fact]
    public async Task The_client_and_the_service_agree_on_the_availability_contract()
    {
        var inventory = ClientToTheRealService();

        (await inventory.FindShortagesAsync([new RequestedItem("IP16-PRO-1TB", 5), new RequestedItem("CASE-01", 1)], Ct))
            .ShouldBe([new StockShortage("IP16-PRO-1TB", 5, 2)]);
        (await inventory.FindShortagesAsync([new RequestedItem("CASE-01", 3)], Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task The_client_and_the_service_agree_on_the_stock_level_contract()
    {
        var inventory = ClientToTheRealService();

        (await inventory.GetStockLevelAsync("CASE-01", Ct)).ShouldBe(new StockLevel("CASE-01", 900, 0, 900));
        (await inventory.GetStockLevelAsync("NOT-TRACKED", Ct)).ShouldBeNull();
    }

    [Fact]
    public async Task A_field_the_service_adds_later_does_not_break_the_client()
    {
        // TOLERANT READER: Inventory v1.1 tells which warehouse is short — an ADDITIVE change, no /v2 needed.
        var inventory = ClientTo(new StubInventory(() => Json(
            """{ "shortages": [ { "sku": "CASE-01", "requested": 3, "available": 1, "warehouse": "HCM-1" } ], "checkedAt": "2026-12-20T08:00:00Z" }""")));

        (await inventory.FindShortagesAsync([new RequestedItem("CASE-01", 3)], Ct)).ShouldBe([new StockShortage("CASE-01", 3, 1)]);
    }

    // ---- DESIGN FOR FAILURE ----

    [Fact]
    public async Task A_slow_Inventory_does_not_hold_the_checkout_hostage()
    {
        // Black Friday: Inventory answers — in 20 seconds. The default HttpClient would wait 100.
        var slow = new StubInventory(() => Json("""{ "shortages": [] }"""), delay: TimeSpan.FromSeconds(20));
        var inventory = ClientTo(slow, new RemoteInventoryOptions(Address) { Timeout = TimeSpan.FromMilliseconds(300) });

        var watch = Stopwatch.StartNew();
        var shortages = await inventory.FindShortagesAsync([new RequestedItem("CASE-01", 1)], Ct);

        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(5));
        shortages.ShouldBeEmpty();   // no answer = no veto: the reservation (saga) decides
    }

    [Fact]
    public async Task An_Inventory_that_is_down_lets_the_order_through_to_the_reservation()
    {
        var inventory = ClientTo(new Network(new StubInventory(() => Json("{}"))) { InventoryIsDown = true });

        (await inventory.FindShortagesAsync([new RequestedItem("CASE-01", 1)], Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task After_repeated_failures_the_circuit_opens_and_Inventory_is_left_alone()
    {
        var failing = new StubInventory(() => Json("""{ "title": "boom" }""", HttpStatusCode.InternalServerError));
        var inventory = ClientTo(failing, new RemoteInventoryOptions(Address) { MinimumThroughput = 5, BreakDuration = TimeSpan.FromMinutes(1) });

        for (var i = 0; i < 12; i++)
            (await inventory.FindShortagesAsync([new RequestedItem("CASE-01", 1)], Ct)).ShouldBeEmpty();

        failing.Calls.ShouldBe(5);   // the breaker opened after 5 failures; the 7 other checks did not even try
    }

    [Fact]
    public async Task The_client_does_not_retry_a_struggling_service()
    {
        var failing = new StubInventory(() => Json("{}", HttpStatusCode.ServiceUnavailable));
        var inventory = ClientTo(failing);

        await inventory.FindShortagesAsync([new RequestedItem("CASE-01", 1)], Ct);

        failing.Calls.ShouldBe(1);   // a retry would multiply the load on a service that is already overloaded
    }

    [Fact]
    public async Task A_stock_level_is_not_advisory_its_failure_reaches_the_caller()
    {
        var inventory = ClientTo(new Network(new StubInventory(() => Json("{}"))) { InventoryIsDown = true });

        await Should.ThrowAsync<HttpRequestException>(() => inventory.GetStockLevelAsync("CASE-01", Ct));
    }
}
