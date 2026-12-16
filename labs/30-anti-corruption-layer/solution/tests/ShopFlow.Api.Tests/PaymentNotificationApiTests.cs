using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure.Payments.SaoPay;
using ShopFlow.Ordering.Infrastructure.Payments.ViXanh;
using ShopFlow.Ordering.Infrastructure.Persistence;

namespace ShopFlow.Api.Tests;

/// <summary>
/// Lab 30 — the providers call the REAL endpoint, each in its own way: SaoPay with a signed GET query string, VíXanh
/// with a signed JSON POST. Test secrets come from configuration, as the real ones would (user-secrets / env vars).
/// </summary>
public class PaymentNotificationApiTests(PaymentNotificationApiTests.Api api) : IClassFixture<PaymentNotificationApiTests.Api>
{
    public sealed class Api : WebApplicationFactory<Program>
    {
        public const string SaoPaySecret = "saopay-test-secret";
        public const string ViXanhSecret = "vixanh-test-secret";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Payments:SaoPay:MerchantCode", "SHOPFLOW01");
            builder.UseSetting("Payments:SaoPay:SecretKey", SaoPaySecret);
            builder.UseSetting("Payments:ViXanh:SecretKey", ViXanhSecret);
        }
    }

    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>An order and what the customer pays for it (price + shipping − discounts), in VND.</summary>
    private async Task<(Guid Id, long Due)> AnOrder()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/orders",
            new { customerId = DemoCustomers.Regular.Value, lines = new[] { new { sku = "CASE-01", quantity = 1, unitPrice = 150_000 } } }, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
        var order = await _client.GetFromJsonAsync<JsonElement>($"/api/v1/orders/{id}", Ct);
        return (id, (long)order.GetProperty("amountDue").GetDecimal());
    }

    private async Task<string> StatusOf(Guid id) =>
        (await _client.GetFromJsonAsync<JsonElement>($"/api/v1/orders/{id}", Ct)).GetProperty("status").GetString()!;

    private static string SaoPayQuery(Guid orderId, string amountTimes100, string responseCode = "00", string secret = Api.SaoPaySecret)
    {
        var fields = new Dictionary<string, string>
        {
            ["sp_TmnCode"] = "SHOPFLOW01", ["sp_TxnRef"] = orderId.ToString("N"), ["sp_Amount"] = amountTimes100,
            ["sp_ResponseCode"] = responseCode, ["sp_TransactionNo"] = "14422574", ["sp_PayDate"] = "20261217093000",
            ["sp_OrderInfo"] = "Thanh toan don hang",
        };
        fields[SaoPaySignature.HashField] = SaoPaySignature.Sign(fields, secret);
        return string.Join('&', fields.Select(f => $"{f.Key}={Uri.EscapeDataString(f.Value)}"));
    }

    [Fact]
    public async Task SaoPay_IPN_pays_the_order_and_gets_its_own_acknowledgement()
    {
        var (id, due) = await AnOrder();

        var response = await _client.GetAsync($"/api/v1/payments/saopay/notifications?{SaoPayQuery(id, $"{due * 100}")}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var ack = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        ack.GetProperty("rspCode").GetString().ShouldBe("00");
        (await StatusOf(id)).ShouldBe("Paid");
    }

    [Fact]
    public async Task A_forged_SaoPay_IPN_is_answered_97_and_pays_nothing()
    {
        var (id, due) = await AnOrder();

        var response = await _client.GetAsync($"/api/v1/payments/saopay/notifications?{SaoPayQuery(id, $"{due * 100}", secret: "guessed")}", Ct);

        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("rspCode").GetString().ShouldBe("97");
        (await StatusOf(id)).ShouldBe("AwaitingPayment");
    }

    [Fact]
    public async Task VíXanh_webhook_pays_the_order_through_the_same_use_case()
    {
        var (id, due) = await AnOrder();
        var fields = new Dictionary<string, string>
        {
            ["partnerRef"] = id.ToString("D"), ["amount"] = $"{due}", ["status"] = "SUCCESS", ["transId"] = "VX-2026-0042",
        };
        fields["signature"] = ViXanhTranslator.Sign(fields, Api.ViXanhSecret);

        var response = await _client.PostAsJsonAsync("/api/v1/payments/vixanh/notifications", fields, Ct);

        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("returnCode").GetInt32().ShouldBe(1);
        (await StatusOf(id)).ShouldBe("Paid");
    }

    [Fact]
    public async Task An_unknown_provider_is_a_404() =>
        (await _client.GetAsync("/api/v1/payments/mysterypay/notifications?code=00", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
}
