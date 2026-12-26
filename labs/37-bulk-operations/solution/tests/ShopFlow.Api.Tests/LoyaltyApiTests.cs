using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ShopFlow.Ordering.Infrastructure.Persistence;

namespace ShopFlow.Api.Tests;

/// <summary>
/// Lab 36 — the capstone's journey across two bounded contexts, in one process (Wolverine local queues):
/// Ordering: paid → Loyalty: points, tier → Ordering: its copy of the tier → pricing. Then a refund takes points back.
/// Its own fixture: An's tier changes here.
/// </summary>
public class LoyaltyApiTests(ShopFlowApi api) : IClassFixture<ShopFlowApi>
{
    private readonly HttpClient _client = api.CreateClient();
    private static readonly Guid An = DemoCustomers.Regular.Value;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(Guid Id, decimal AmountDue)> PlaceAndPay(string sku, int quantity, decimal unitPrice)
    {
        var placed = await _client.PostAsJsonAsync("/api/v1/orders",
            new { customerId = An, lines = new[] { new { sku, quantity, unitPrice } } }, Ct);
        placed.StatusCode.ShouldBe(HttpStatusCode.Created, await placed.Content.ReadAsStringAsync(Ct));
        var id = (await placed.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
        var due = (await _client.GetFromJsonAsync<JsonElement>($"/api/v1/orders/{id}", Ct)).GetProperty("amountDue").GetDecimal();
        (await _client.PostAsJsonAsync($"/api/v1/orders/{id}/payments", new { amountReceived = due }, Ct)).EnsureSuccessStatusCode();
        return (id, due);
    }

    private async Task<JsonElement> Member(Func<JsonElement, bool> until) =>
        await Eventually.Until(async () =>
        {
            var response = await _client.GetAsync($"/api/v1/loyalty/members/{An}", Ct);
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<JsonElement>(Ct) : default;
        }, m => m.ValueKind == JsonValueKind.Object && until(m));

    [Fact]
    public async Task Points_earned_in_Loyalty_make_her_Gold_and_Ordering_prices_her_as_Gold()
    {
        // A VIP-only campaign: its audience counts the customers ORDERING sees as Gold or Platinum — Linh only, so far.
        (await _client.PostAsJsonAsync("/api/v1/promotions", new
        {
            code = "VIP-ONLY", percentOff = 5m, subtotalOver = 0m, segment = "VipMembers", startsAt = DateTimeOffset.UtcNow.AddHours(-1),
        }, Ct)).EnsureSuccessStatusCode();
        (await _client.GetFromJsonAsync<JsonElement>("/api/v1/promotions/VIP-ONLY/audience", Ct)).GetProperty("customers").GetInt32().ShouldBe(1);

        // 5 × 25.000.000 đ, first-time buyer → WELCOME-VIP 10% → 112.500.000 đ paid → 11.250 points at ×1 → Gold.
        var (order, paid) = await PlaceAndPay("IP16-128", 5, 25_000_000m);
        paid.ShouldBe(112_500_000m);

        var member = await Member(m => m.GetProperty("tier").GetString() == "Gold");
        member.GetProperty("tier").GetString().ShouldBe("Gold");
        member.GetProperty("balance").GetInt32().ShouldBe(11_250);
        member.GetProperty("history").EnumerateArray().Single().GetProperty("orderId").GetGuid().ShouldBe(order);

        // MembershipTierChanged → Ordering moved ITS copy: the audience (SQL-style count over Ordering's customers) sees her.
        var audience = await Eventually.Until(
            () => _client.GetFromJsonAsync<JsonElement>("/api/v1/promotions/VIP-ONLY/audience", Ct),
            a => a.GetProperty("customers").GetInt32() == 2);
        audience.GetProperty("customers").GetInt32().ShouldBe(2);

        // A refund of 50.000.000 đ takes back the 5.000 points that money earned — the tier stays (no downgrade here).
        (await _client.PostAsJsonAsync($"/api/v1/orders/{order}/refunds", new { amount = 50_000_000m, reason = "One phone returned" }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var after = await Member(m => m.GetProperty("balance").GetInt32() < 11_250);
        (after.GetProperty("balance").GetInt32(), after.GetProperty("tier").GetString()).ShouldBe((6_250, "Gold"));
    }

    [Fact]
    public async Task A_customer_who_never_paid_has_no_loyalty_account_yet()
    {
        var response = await _client.GetAsync($"/api/v1/loyalty/members/{Guid.CreateVersion7()}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString().ShouldBe("loyalty.member_not_found");
    }
}
