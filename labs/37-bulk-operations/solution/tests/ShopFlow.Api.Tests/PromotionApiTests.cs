using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ShopFlow.Ordering.Infrastructure.Persistence;

namespace ShopFlow.Api.Tests;

/// <summary>Lab 23 — its own fixture: the two demo customers (An: Regular, first-time; Linh: Gold) are untouched here.</summary>
public class PromotionApiTests(ShopFlowApi api) : IClassFixture<ShopFlowApi>
{
    private readonly HttpClient _client = api.CreateClient();
    private static readonly Guid Linh = DemoCustomers.Gold.Value;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_audience_of_a_promotion_is_its_rule_and_a_count()
    {
        var response = await _client.GetAsync("/api/v1/promotions/welcome-vip/audience", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: Ct);
        body.GetProperty("code").GetString().ShouldBe("WELCOME-VIP");
        body.GetProperty("rule").GetString().ShouldBe("(VIP member OR first-time buyer)");
        body.GetProperty("customers").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task An_unknown_promotion_is_a_404_problem()
    {
        var response = await _client.GetAsync("/api/v1/promotions/black-friday/audience", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        (await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: Ct)).GetProperty("code").GetString().ShouldBe("promotion.not_found");
    }

    // Lab 36 — Marketing runs the store: draft → activate → pause → end, and the checkout follows.

    private Task<HttpResponseMessage> Draft(string code, decimal percentOff, string segment = "VipMembers",
        DateTimeOffset? startsAt = null, DateTimeOffset? endsAt = null) =>
        _client.PostAsJsonAsync("/api/v1/promotions",
            new { code, percentOff, subtotalOver = 0, segment, startsAt = startsAt ?? DateTimeOffset.UtcNow.AddHours(-1), endsAt }, Ct);

    private Task<HttpResponseMessage> Do(string code, string decision) =>
        _client.PostAsync($"/api/v1/promotions/{code}/{decision}", null, Ct);

    /// <summary>Linh (Gold) orders 4 cases (600.000 đ) and cancels at once — the discount is all we look at.</summary>
    private async Task<decimal> DiscountOfLinhsNextOrder()
    {
        var placed = await _client.PostAsJsonAsync("/api/v1/orders",
            new { customerId = Linh, lines = new[] { new { sku = "CASE-01", quantity = 4, unitPrice = 150_000 } } }, Ct);
        placed.StatusCode.ShouldBe(HttpStatusCode.Created, await placed.Content.ReadAsStringAsync(Ct));
        var id = (await placed.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
        var order = await _client.GetFromJsonAsync<JsonElement>($"/api/v1/orders/{id}", Ct);
        (await _client.PostAsJsonAsync($"/api/v1/customers/{Linh}/orders/{id}/cancel", new { reason = "test" }, Ct)).EnsureSuccessStatusCode();
        return order.GetProperty("discount").GetDecimal();
    }

    [Fact]
    public async Task A_campaign_marketing_activates_is_offered_at_the_next_checkout_and_gone_when_paused()
    {
        var before = await DiscountOfLinhsNextOrder();           // Gold 5% + WELCOME-VIP 10% = 30.000 + 57.000
        before.ShouldBe(87_000m);

        (await Draft("VIP-15", 15m)).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await DiscountOfLinhsNextOrder()).ShouldBe(before);     // a draft is offered to nobody

        (await Do("vip-15", "activate")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await DiscountOfLinhsNextOrder()).ShouldBe(30_000m + 85_500m);   // the best promotion wins: 15% of 570.000

        (await Do("VIP-15", "pause")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await DiscountOfLinhsNextOrder()).ShouldBe(before);
    }

    [Fact]
    public async Task A_scheduled_campaign_starts_by_itself()
    {
        (await Draft("LATER-20", 20m, startsAt: DateTimeOffset.UtcNow.AddDays(3))).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await Do("LATER-20", "activate")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await DiscountOfLinhsNextOrder()).ShouldBe(87_000m);   // active, but its window has not opened

        var listed = await _client.GetFromJsonAsync<JsonElement>("/api/v1/promotions", Ct);
        listed.EnumerateArray().Single(p => p.GetProperty("code").GetString() == "LATER-20")
            .GetProperty("status").GetString().ShouldBe("Active");
    }

    [Fact]
    public async Task An_ended_campaign_never_runs_again()
    {
        await Draft("ONCE-5", 5m);
        await Do("ONCE-5", "activate");
        (await Do("ONCE-5", "end")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var again = await Do("ONCE-5", "activate");

        again.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await again.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString().ShouldBe("promotion.ended");
    }

    [Fact]
    public async Task Two_campaigns_cannot_share_a_code()
    {
        (await Draft("TWICE", 5m)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var second = await Draft("twice", 7m);

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await second.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString().ShouldBe("promotion.code_taken");
    }

    [Fact]
    public async Task A_segment_is_a_name_from_the_list_never_a_rule_sent_by_the_client()
    {
        var response = await Draft("RULE-X", 5m, segment: "c => c.Tier == \"Gold\"");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("VipMembersOrFirstTimeBuyers");
    }

    [Fact]
    public async Task The_audience_of_a_new_campaign_is_counted_from_its_segment()
    {
        await Draft("FIRST-TIMERS", 5m, segment: "FirstTimeBuyers");

        var audience = await _client.GetFromJsonAsync<JsonElement>("/api/v1/promotions/first-timers/audience", Ct);

        audience.GetProperty("rule").GetString().ShouldBe("first-time buyer");
        audience.GetProperty("customers").GetInt32().ShouldBe(2);   // neither demo customer has paid an order here
    }
}
