using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ShopFlow.Api.Tests;

/// <summary>Lab 23 — its own fixture: the two demo customers (An: Regular, first-time; Linh: Gold) are untouched here.</summary>
public class PromotionApiTests(ShopFlowApi api) : IClassFixture<ShopFlowApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly HttpClient _client = api.CreateClient();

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
}
