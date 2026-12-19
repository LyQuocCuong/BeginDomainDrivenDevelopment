using System.Net;
using System.Net.Http.Json;
using ShopFlow.Bootstrapper.Strangler;
using static ShopFlow.Api.Tests.Strangler.LegacyServer;

namespace ShopFlow.Api.Tests.Strangler;

/// <summary>
/// Lab 34 — the BEHAVIOUR COMPARISON TABLE. Every scenario runs twice on fresh data: straight against the legacy app,
/// and through the facade after the stock cutover. What the client sees (status + body of every request) must be the
/// SAME — except for the few differences we decided on, each listed with its reason. A behaviour that changes without
/// being on that list is a bug of the migration: a forgotten field, a forgotten quirk, a forgotten feature.
/// </summary>
public sealed class BehaviourComparisonTests
{
    private static readonly HttpMethod Get = HttpMethod.Get, Post = HttpMethod.Post, Put = HttpMethod.Put;

    private static object Order(int productId, int quantity, string? coupon = null) => new
    {
        customerEmail = "test@example.com", shippingAddress = "1 Le Loi, District 1, HCMC", couponCode = coupon,
        items = new[] { new { productId, quantity } },
    };

    private static object[] Marketplace(string sku, int qty) =>
        [new { externalId = "MKP-1", buyerEmail = "buyer@example.com", address = "Hanoi", sku, qty }];

    /// <summary>The scenarios, each a list of requests. Taken from Lab 00's characterization tests and rule inventory.</summary>
    public static readonly IReadOnlyDictionary<string, Func<HttpClient, Task<string[]>>> Scenarios =
        new Dictionary<string, Func<HttpClient, Task<string[]>>>
        {
            ["the product list"] = async c => [await Transcript.LineAsync(c, Get, "/api/products")],
            ["one cable: standard shipping, stock taken"] = async c =>
            [
                await Transcript.LineAsync(c, Post, "/api/orders", Order(Cable, 1)),
                await Transcript.LineAsync(c, Get, "/api/orders/1"),
                await Transcript.LineAsync(c, Get, "/api/products"),
            ],
            ["free shipping from 3 items"] = async c => [await Transcript.LineAsync(c, Post, "/api/orders", Order(Cable, 3))],
            ["SF-1001 bug 2: the coupon also discounts the shipping fee (not this slice)"] = async c =>
                [await Transcript.LineAsync(c, Post, "/api/orders", Order(AirPods, 1, "SALE10"))],
            ["SF-1001 bug 2b: changing the address drops the discount (not this slice)"] = async c =>
            [
                await Transcript.LineAsync(c, Post, "/api/orders", Order(AirPods, 1, "SALE10")),
                await Transcript.LineAsync(c, Put, "/api/orders/1/address", new { shippingAddress = "99 Nguyen Hue, HCMC" }),
            ],
            ["SF-1001 bug 3: a cancelled order can be shipped (not this slice)"] = async c =>
            [
                await Transcript.LineAsync(c, Post, "/api/orders", Order(Cable, 1)),
                await Transcript.LineAsync(c, Post, "/api/orders/1/cancel"),
                await Transcript.LineAsync(c, Post, "/api/admin/orders/1/ship"),
            ],
            ["paid, then shipped"] = async c =>
            [
                await Transcript.LineAsync(c, Post, "/api/orders", Order(AirPods, 2)),
                await Transcript.LineAsync(c, Post, "/api/admin/orders/1/mark-paid"),
                await Transcript.LineAsync(c, Post, "/api/admin/orders/1/ship"),
            ],
            ["a cancel gives the stock back"] = async c =>
            [
                await Transcript.LineAsync(c, Post, "/api/orders", Order(AirPods, 2)),
                await Transcript.LineAsync(c, Post, "/api/orders/1/cancel"),
                await Transcript.LineAsync(c, Get, "/api/products"),
            ],
            ["an order without items is refused"] = async c =>
                [await Transcript.LineAsync(c, Post, "/api/orders", new { customerEmail = "x@example.com", shippingAddress = "x", items = Array.Empty<object>() })],
            ["an unknown order is not found"] = async c => [await Transcript.LineAsync(c, Get, "/api/orders/999")],
            ["an unknown product is a server error (yes, really)"] = async c => [await Transcript.LineAsync(c, Post, "/api/orders", Order(42, 1))],
            ["a marketplace order with an unknown SKU is skipped"] = async c =>
                [await Transcript.LineAsync(c, Post, "/api/import/marketplace-orders", Marketplace("NOPE-1", 1))],
            ["a marketplace order: no shipping fee, source Marketplace"] = async c =>
            [
                await Transcript.LineAsync(c, Post, "/api/import/marketplace-orders", Marketplace("CBL-USBC", 2)),
                await Transcript.LineAsync(c, Get, "/api/orders/1"),
                await Transcript.LineAsync(c, Get, "/api/products"),
            ],
            // ↓ the INTENDED differences — see their own tests below.
            ["SF-1001 bug 1: the web shop oversells"] = async c =>
            [
                await Transcript.LineAsync(c, Post, "/api/orders", Order(IPhone, 3)),
                await Transcript.LineAsync(c, Get, "/api/products"),
            ],
            ["SF-1001 bug 1b: the marketplace import oversells"] = async c =>
            [
                await Transcript.LineAsync(c, Post, "/api/import/marketplace-orders", Marketplace("IP16-128", 2)),
                await Transcript.LineAsync(c, Get, "/api/products"),
            ],
            ["a cancelled order cancelled again gives its stock back twice"] = async c =>
            [
                await Transcript.LineAsync(c, Post, "/api/orders", Order(AirPods, 1)),
                await Transcript.LineAsync(c, Post, "/api/orders/1/cancel"),
                await Transcript.LineAsync(c, Post, "/api/orders/1/cancel"),
                await Transcript.LineAsync(c, Get, "/api/products"),
            ],
        };

    /// <summary>The differences we CHOSE, and why. Anything else that differs fails the table.</summary>
    public static readonly IReadOnlyDictionary<string, string> IntendedDifferences = new Dictionary<string, string>
    {
        ["SF-1001 bug 1: the web shop oversells"] = "Inventory refuses (409) what is not in stock.",
        ["SF-1001 bug 1b: the marketplace import oversells"] = "Inventory refuses it: the order is skipped, the stock stays 1.",
        ["a cancelled order cancelled again gives its stock back twice"] = "Inventory gives an order's units back once.",
    };

    public static TheoryData<string> SameBehaviour() =>
        new(Scenarios.Keys.Where(name => !IntendedDifferences.ContainsKey(name)));

    private static async Task<(string[] Legacy, string[] Facade)> RunBothWaysAsync(string scenario, Owner stock = Owner.New)
    {
        await using var direct = new LegacyServer();
        var legacy = await Scenarios[scenario](direct.CreateClient());

        await using var behind = new LegacyServer();
        await using var facade = new StranglerApi(behind, stock);
        await facade.SyncStockAsync();   // the cutover: Inventory starts from the legacy numbers
        return (legacy, await Scenarios[scenario](facade.CreateClient()));
    }

    [Theory]
    [MemberData(nameof(SameBehaviour))]
    public async Task Through_the_facade_the_client_sees_exactly_what_the_legacy_app_answers(string scenario)
    {
        var (legacy, facade) = await RunBothWaysAsync(scenario);

        facade.ShouldBe(legacy, $"'{scenario}' changed without being an intended difference");
    }

    [Fact]
    public void Every_intended_difference_is_a_scenario_of_the_table() =>
        IntendedDifferences.Keys.ShouldAllBe(name => Scenarios.ContainsKey(name));

    [Fact]
    public async Task Intended_bug_1_the_web_shop_no_longer_oversells()
    {
        var (legacy, facade) = await RunBothWaysAsync("SF-1001 bug 1: the web shop oversells");

        legacy[0].ShouldStartWith("POST /api/orders → 201");
        legacy[1].ShouldContain("\"sku\":\"IP16-128\",\"name\":\"iPhone 16 128GB\",\"price\":25000000,\"stock\":-2");
        facade[0].ShouldStartWith("POST /api/orders → 409");
        facade[0].ShouldContain("legacy.out_of_stock");
        facade[1].ShouldContain("\"sku\":\"IP16-128\",\"name\":\"iPhone 16 128GB\",\"price\":25000000,\"stock\":1");
    }

    [Fact]
    public async Task Intended_bug_1b_the_marketplace_import_no_longer_oversells()
    {
        var (legacy, facade) = await RunBothWaysAsync("SF-1001 bug 1b: the marketplace import oversells");

        legacy[0].ShouldBe("POST /api/import/marketplace-orders → 200 [1]");
        facade[0].ShouldBe("POST /api/import/marketplace-orders → 200 []");   // same shape, the order is not created
        facade[1].ShouldContain("\"stock\":1");
    }

    [Fact]
    public async Task Intended_a_second_cancel_gives_nothing_back()
    {
        var (legacy, facade) = await RunBothWaysAsync("a cancelled order cancelled again gives its stock back twice");

        legacy[3].ShouldContain("\"sku\":\"APP-PRO2\",\"name\":\"AirPods Pro 2\",\"price\":5000000,\"stock\":11");
        facade[3].ShouldContain("\"sku\":\"APP-PRO2\",\"name\":\"AirPods Pro 2\",\"price\":5000000,\"stock\":10");
    }

    [Theory]
    [InlineData("SF-1001 bug 1: the web shop oversells")]
    [InlineData("SF-1001 bug 1b: the marketplace import oversells")]
    [InlineData("one cable: standard shipping, stock taken")]
    public async Task Step_0_a_facade_that_owns_nothing_changes_nothing_not_even_the_bugs(string scenario)
    {
        var (legacy, facade) = await RunBothWaysAsync(scenario, Owner.Legacy);

        facade.ShouldBe(legacy);
    }

    [Fact]
    public async Task The_legacy_app_behind_the_facade_is_really_called()
    {
        await using var behind = new LegacyServer();
        await using var facade = new StranglerApi(behind);
        await facade.SyncStockAsync();

        (await facade.CreateClient().PostAsJsonAsync("/api/orders", Order(Cable, 1), TestContext.Current.CancellationToken))
            .StatusCode.ShouldBe(HttpStatusCode.Created);

        // Straight to the legacy app: the order is there — the legacy app still owns the orders.
        (await behind.CreateClient().GetAsync("/api/orders/1", TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
