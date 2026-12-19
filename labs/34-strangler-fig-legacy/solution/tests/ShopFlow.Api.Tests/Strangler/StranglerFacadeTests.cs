using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Inventory.Contracts;
using static ShopFlow.Api.Tests.Strangler.LegacyServer;

namespace ShopFlow.Api.Tests.Strangler;

/// <summary>
/// Lab 34 — the facade's own rules for the stock capability: the cutover (initial load), one stock rule for both
/// doors, the temporary sync of cancellations, reconciliation, and the compensation when the check loses a race.
/// </summary>
public sealed class StranglerFacadeTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly LegacyServer _legacy = new();
    private StranglerApi _facade = null!;
    private HttpClient _client = null!;

    public ValueTask InitializeAsync()
    {
        _facade = new StranglerApi(_legacy);
        _client = _facade.CreateClient();
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await _facade.DisposeAsync();
        await _legacy.DisposeAsync();
    }

    private static object Order(int productId, int quantity) => new
    {
        customerEmail = "test@example.com", shippingAddress = "1 Le Loi, HCMC", items = new[] { new { productId, quantity } },
    };

    private async Task<int> LegacyStock(int productId) =>
        (await _legacy.CreateClient().GetFromJsonAsync<JsonArray>("/api/products", Ct))!
        .Single(p => (int)p!["id"]! == productId)!["stock"]!.GetValue<int>();

    private async Task<JsonElement> NewStock(string sku) =>
        await _client.GetFromJsonAsync<JsonElement>($"/api/v1/inventory/{sku}", Ct);

    private static Dictionary<string, string> Actions(JsonArray report) =>
        report.ToDictionary(r => (string)r!["sku"]!, r => (string)r!["action"]!);

    [Fact]
    public async Task The_cutover_dry_run_shows_the_gap_and_the_sync_closes_it()
    {
        // The new Inventory has its own demo stock (IP16-128: 50, APP-PRO2: 500) and has never heard of CBL-USBC.
        var dryRun = await _facade.SyncStockAsync(dryRun: true);
        Actions(dryRun).ShouldBe(new Dictionary<string, string>
        {
            ["IP16-128"] = "adjust -49", ["APP-PRO2"] = "adjust -490", ["CBL-USBC"] = "receive 100",
        });
        (await NewStock("IP16-128")).GetProperty("available").GetInt32().ShouldBe(50);   // a dry run changes nothing

        await _facade.SyncStockAsync();

        (await NewStock("IP16-128")).GetProperty("available").GetInt32().ShouldBe(1);
        (await NewStock("CBL-USBC")).GetProperty("available").GetInt32().ShouldBe(100);
        Actions(await _facade.SyncStockAsync(dryRun: true)).Values.ShouldAllBe(a => a == "in sync");
    }

    [Fact]
    public async Task A_web_order_holds_its_units_in_Inventory_and_the_next_one_is_refused_before_the_legacy_app_sees_it()
    {
        await _facade.SyncStockAsync();

        (await _client.PostAsJsonAsync("/api/orders", Order(IPhone, 1), Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
        var stock = await NewStock("IP16-128");
        (stock.GetProperty("reserved").GetInt32(), stock.GetProperty("available").GetInt32()).ShouldBe((1, 0));

        var refused = await _client.PostAsJsonAsync("/api/orders", Order(IPhone, 1), Ct);
        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await refused.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString().ShouldBe("legacy.out_of_stock");

        (await _legacy.CreateClient().GetAsync("/api/orders/2", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await LegacyStock(IPhone)).ShouldBe(0);   // never negative again
    }

    [Fact]
    public async Task Both_doors_obey_the_same_stock_rule()
    {
        await _facade.SyncStockAsync();
        await _client.PostAsJsonAsync("/api/orders", Order(IPhone, 1), Ct);   // the web shop takes the last iPhone

        var import = await _client.PostAsJsonAsync("/api/import/marketplace-orders", new[]
        {
            new { externalId = "MKP-7", buyerEmail = "a@example.com", address = "Hanoi", sku = "IP16-128", qty = 1 },
            new { externalId = "MKP-8", buyerEmail = "b@example.com", address = "Hue", sku = "CBL-USBC", qty = 2 },
        }, Ct);

        import.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await import.Content.ReadFromJsonAsync<int[]>(Ct)).ShouldBe([2]);      // only the cable order was created
        import.Headers.GetValues("X-Stock-Refused").ShouldBe(["MKP-7"]);
        (await LegacyStock(IPhone)).ShouldBe(0);
        (await NewStock("CBL-USBC")).GetProperty("available").GetInt32().ShouldBe(98);
    }

    [Fact]
    public async Task Cancelling_an_order_placed_after_the_cutover_releases_its_hold()
    {
        await _facade.SyncStockAsync();
        await _client.PostAsJsonAsync("/api/orders", Order(AirPods, 3), Ct);

        (await _client.PostAsync("/api/orders/1/cancel", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var stock = await NewStock("APP-PRO2");
        (stock.GetProperty("onHand").GetInt32(), stock.GetProperty("reserved").GetInt32()).ShouldBe((10, 0));
    }

    [Fact]
    public async Task Cancelling_an_order_placed_before_the_cutover_brings_its_units_back_as_a_receipt()
    {
        // Yesterday, straight on the legacy app: 4 AirPods sold (legacy stock 10 → 6). Then the cutover: Inventory = 6.
        (await _legacy.CreateClient().PostAsJsonAsync("/api/orders", Order(AirPods, 4), Ct)).EnsureSuccessStatusCode();
        await _facade.SyncStockAsync();
        (await NewStock("APP-PRO2")).GetProperty("available").GetInt32().ShouldBe(6);

        await _client.PostAsync("/api/orders/1/cancel", null, Ct);   // that old order holds nothing in Inventory

        (await NewStock("APP-PRO2")).GetProperty("available").GetInt32().ShouldBe(10);
        (await LegacyStock(AirPods)).ShouldBe(10);
    }

    [Fact]
    public async Task After_a_day_of_trading_both_stores_agree_until_a_legacy_bug_makes_them_drift()
    {
        (await _legacy.CreateClient().PostAsJsonAsync("/api/orders", Order(Cable, 5), Ct)).EnsureSuccessStatusCode();   // before
        await _facade.SyncStockAsync();
        await _client.PostAsJsonAsync("/api/orders", Order(Cable, 7), Ct);
        await _client.PostAsJsonAsync("/api/orders", Order(IPhone, 3), Ct);                                         // refused
        await _client.PostAsJsonAsync("/api/import/marketplace-orders",
            new[] { new { externalId = "MKP-1", buyerEmail = "x@example.com", address = "x", sku = "APP-PRO2", qty = 2 } }, Ct);
        await _client.PostAsync("/api/orders/1/cancel", null, Ct);   // the order from before the cutover
        await _client.PostAsync("/api/orders/2/cancel", null, Ct);

        // RECONCILIATION: the legacy column (still updated by the legacy app) and Inventory tell the same story.
        Actions(await _facade.SyncStockAsync(dryRun: true)).Values.ShouldAllBe(a => a == "in sync");

        await _client.PostAsync("/api/orders/2/cancel", null, Ct);   // the same order cancelled AGAIN

        // Now they differ: the legacy app gave the 7 cables back a second time (a Lab 00 bug the facade does not
        // copy). The report shows WHERE to look — it is not an order to obey: after the cutover Inventory is the truth.
        Actions(await _facade.SyncStockAsync(dryRun: true)).ShouldBe(new Dictionary<string, string>
        {
            ["IP16-128"] = "in sync", ["APP-PRO2"] = "in sync", ["CBL-USBC"] = "adjust +7",
        });
    }

    [Fact]
    public async Task An_order_that_loses_the_race_for_the_last_unit_is_cancelled_again_in_the_legacy_app()
    {
        // The check is not a lock: here it always says "available" (another request may take the units in between).
        await using var facade = new StranglerApi(_legacy, services: s =>
        {
            var real = s.Last(d => d.ServiceType == typeof(IInventoryModule));
            s.Remove(real);
            s.AddScoped<IInventoryModule>(sp =>
                new CheckThatSeesNoShortage((IInventoryModule)ActivatorUtilities.CreateInstance(sp, real.ImplementationType!)));
        });
        await facade.SyncStockAsync();

        var response = await facade.CreateClient().PostAsJsonAsync("/api/orders", Order(IPhone, 3), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);                  // the HOLD refused it
        var order = await _legacy.CreateClient().GetFromJsonAsync<JsonElement>("/api/orders/1", Ct);
        order.GetProperty("status").GetString().ShouldBe("Canceled");           // the compensation
        (await LegacyStock(IPhone)).ShouldBe(1);
    }

    private sealed class CheckThatSeesNoShortage(IInventoryModule inner) : IInventoryModule
    {
        public Task<IReadOnlyList<StockShortage>> FindShortagesAsync(IReadOnlyCollection<RequestedItem> items, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<StockShortage>>([]);

        public Task<StockLevel?> GetStockLevelAsync(string sku, CancellationToken ct = default) => inner.GetStockLevelAsync(sku, ct);
    }
}
