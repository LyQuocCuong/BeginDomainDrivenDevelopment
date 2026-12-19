using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Payments;
using ShopFlow.Ordering.Infrastructure.Payments.SaoPay;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Application.Tests.Payments;

/// <summary>
/// Lab 30 — refunds through SaoPay's ACL, against a FAKE SaoPay server (an HttpMessageHandler): it checks what we send
/// the way SaoPay would (signature, amount x100, merchant) and answers with scripted response codes.
/// The Lab 25 decorators still wrap the gateway: SaoPay's "91" becomes OUR "unavailable" and is retried.
/// </summary>
public class SaoPayRefundTests : IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly OrderId Order = new(Guid.Parse("0193f0aa-0000-7000-8000-0000000000bb"));

    private readonly FakeSaoPayServer _saoPay = new();
    private readonly ServiceProvider _services;

    public SaoPayRefundTests()
    {
        var services = new ServiceCollection()
            .AddOrderingModule(payments: new PaymentProviderOptions(
                ProviderMessages.SaoPay with { ApiBaseUrl = new Uri("https://api.saopay.test/") }))
            .AddCatalogModule().AddInventoryModule()
            .AddSingleton(PaymentRetryOptions.Immediate(retries: 2));
        services.AddHttpClient<SaoPayClient>().ConfigurePrimaryHttpMessageHandler(() => _saoPay);
        _services = services.BuildServiceProvider();
    }

    private Task Refund(decimal amount) =>
        _services.GetRequiredService<IPaymentGateway>().RefundAsync(Order, Money.Vnd(amount), "Returned goods", Ct);

    [Fact]
    public async Task A_refund_is_sent_in_SaoPay_s_words_signed_and_in_VND_x100()
    {
        await Refund(150_000m);

        var request = _saoPay.Requests.ShouldHaveSingleItem();
        request["sp_Command"].ShouldBe("refund");
        request["sp_TmnCode"].ShouldBe("SHOPFLOW01");
        request["sp_TxnRef"].ShouldBe(Order.Value.ToString("N"));
        request["sp_Amount"].ShouldBe("15000000");
        SaoPaySignature.IsValid(request, ProviderMessages.SaoPay.SecretKey).ShouldBeTrue();
    }

    [Fact]
    public async Task SaoPay_s_bank_busy_code_is_our_unavailable_so_the_refund_is_retried()
    {
        _saoPay.Answer("91", "00");

        await Refund(150_000m);

        _saoPay.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task An_HTTP_503_is_unavailable_too()
    {
        _saoPay.AnswerStatus(HttpStatusCode.ServiceUnavailable);

        await Should.ThrowAsync<PaymentGatewayUnavailableException>(() => Refund(150_000m));
        _saoPay.Requests.Count.ShouldBe(3);   // 1 attempt + 2 retries, then it gives up
    }

    [Fact]
    public async Task A_refusal_is_not_retried()
    {
        _saoPay.Answer("02");   // e.g. the refund window is closed

        await Should.ThrowAsync<PaymentRefusedException>(() => Refund(150_000m));
        _saoPay.Requests.Count.ShouldBe(1);
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    private sealed class FakeSaoPayServer : HttpMessageHandler
    {
        private readonly Queue<string> _codes = new();
        private HttpStatusCode? _status;

        public List<Dictionary<string, string>> Requests { get; } = [];

        public void Answer(params string[] codes)
        {
            foreach (var code in codes) _codes.Enqueue(code);
        }

        public void AnswerStatus(HttpStatusCode status) => _status = status;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            request.RequestUri!.AbsolutePath.ShouldBe("/merchant/refund");
            var body = (await request.Content!.ReadFromJsonAsync<Dictionary<string, JsonElement>>(ct))!
                .ToDictionary(f => f.Key, f => f.Value.GetString()!);
            Requests.Add(body);

            if (_status is { } status) return new HttpResponseMessage(status);
            var code = _codes.TryDequeue(out var next) ? next : "00";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new Dictionary<string, string> { ["sp_ResponseCode"] = code, ["sp_Message"] = $"code {code}" }),
            };
        }
    }
}
