using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure.Payments.SaoPay;
using ShopFlow.Ordering.Infrastructure.Payments.ViXanh;
using ShopFlow.SharedKernel;
using static ShopFlow.Ordering.Application.Tests.Payments.ProviderMessages;

namespace ShopFlow.Ordering.Application.Tests.Payments;

/// <summary>
/// Lab 30 — each provider's Anti-Corruption Layer on its own: raw fields in, ShopFlow's <see cref="PaymentResult"/> out.
/// No HTTP, no database: the translation is pure, so it is tested like the domain.
/// </summary>
public class PaymentAclTests
{
    private static readonly OrderId Order = new(Guid.Parse("0193f0aa-0000-7000-8000-0000000000aa"));
    private readonly SaoPayNotifications _saoPay = new(ProviderMessages.SaoPay);
    private readonly ViXanhWebhooks _viXanh = new(ProviderMessages.ViXanh);

    [Fact]
    public void SaoPay_00_is_a_successful_payment_and_its_amount_is_divided_by_100()
    {
        var result = _saoPay.Read(SaoPayIpn(Order, "15000000")).ShouldSucceed();

        result.ShouldBe(new PaymentResult.Succeeded(Order, Money.Vnd(150_000m), "14422574"));
    }

    [Theory]
    [InlineData("24", PaymentDeclineReason.CancelledByCustomer)]
    [InlineData("51", PaymentDeclineReason.InsufficientFunds)]
    [InlineData("07", PaymentDeclineReason.SuspectedFraud)]
    [InlineData("13", PaymentDeclineReason.Other)]   // a code ShopFlow does not treat differently
    public void Every_other_SaoPay_code_is_a_declined_payment_with_OUR_reason(string code, PaymentDeclineReason reason) =>
        _saoPay.Read(SaoPayIpn(Order, "15000000", code)).ShouldSucceed()
            .ShouldBe(new PaymentResult.Declined(Order, reason));

    [Fact]
    public void A_SaoPay_notification_changed_after_signing_is_refused()
    {
        var forged = SaoPayIpn(Order, "100");   // 1 ₫ …
        forged["sp_Amount"] = "15000000";       // … "paid" 150 000 ₫

        _saoPay.Read(forged).ShouldFailWith("payment.invalid_signature");
    }

    [Fact]
    public void A_SaoPay_notification_signed_with_another_key_is_refused() =>
        _saoPay.Read(SaoPayIpn(Order, "15000000", secret: "guessed-secret")).ShouldFailWith("payment.invalid_signature");

    [Fact]
    public void A_SaoPay_notification_for_another_merchant_is_refused() =>
        _saoPay.Read(SaoPayIpn(Order, "15000000", merchant: "OTHERSHOP")).ShouldFailWith("payment.malformed_notification");

    [Fact]
    public void VíXanh_SUCCESS_is_the_same_successful_payment_in_plain_VND()
    {
        var result = _viXanh.Read(ViXanhWebhook(Order, "150000")).ShouldSucceed();

        result.ShouldBe(new PaymentResult.Succeeded(Order, Money.Vnd(150_000m), "VX-2026-0042"));
    }

    [Fact]
    public void Two_providers_two_languages_one_meaning()
    {
        // SaoPay: GET, "00", 15000000 (x100), sp_TxnRef without dashes, HMAC-SHA512.
        // VíXanh: JSON, "SUCCESS", 150000, partnerRef with dashes, HMAC-SHA256. Inside ShopFlow: the same fact.
        var fromSaoPay = (PaymentResult.Succeeded)_saoPay.Read(SaoPayIpn(Order, "15000000")).ShouldSucceed();
        var fromViXanh = (PaymentResult.Succeeded)_viXanh.Read(ViXanhWebhook(Order, "150000")).ShouldSucceed();

        (fromSaoPay.OrderId, fromSaoPay.Amount).ShouldBe((fromViXanh.OrderId, fromViXanh.Amount));
    }

    [Theory]
    [InlineData("CANCELLED", PaymentDeclineReason.CancelledByCustomer)]
    [InlineData("INSUFFICIENT_BALANCE", PaymentDeclineReason.InsufficientFunds)]
    [InlineData("FAILED", PaymentDeclineReason.Other)]
    public void VíXanh_statuses_become_the_same_decline_reasons(string status, PaymentDeclineReason reason) =>
        _viXanh.Read(ViXanhWebhook(Order, "150000", status)).ShouldSucceed().ShouldBe(new PaymentResult.Declined(Order, reason));

    [Fact]
    public void A_VíXanh_webhook_with_a_wrong_signature_is_refused() =>
        _viXanh.Read(ViXanhWebhook(Order, "150000", secret: "guessed-secret")).ShouldFailWith("payment.invalid_signature");

    [Theory]
    [InlineData(null, "00")]
    [InlineData("payment.invalid_signature", "97")]
    [InlineData("order.not_found", "01")]
    [InlineData("order.amount_mismatch", "04")]
    [InlineData("order.not_awaiting_payment", "02")]
    public void Our_outcome_is_acknowledged_in_SaoPay_codes(string? errorCode, string rspCode)
    {
        var outcome = errorCode is null
            ? ShopFlow.BuildingBlocks.Domain.Result.Success()
            : ShopFlow.BuildingBlocks.Domain.Result.Failure(new ShopFlow.BuildingBlocks.Domain.Error(errorCode, "…"));

        _saoPay.Acknowledge(outcome).ShouldBeOfType<SaoPayAcknowledgement>().RspCode.ShouldBe(rspCode);
    }

    [Fact]
    public void Amounts_go_to_SaoPay_x100_and_only_in_VND()
    {
        SaoPayTranslator.ToSaoPayAmount(Money.Vnd(150_000m)).ShouldBe("15000000");
        SaoPayTranslator.FromSaoPayAmount("15000000").ShouldBe(Money.Vnd(150_000m));
        Should.Throw<ArgumentException>(() => SaoPayTranslator.ToSaoPayAmount(new Money(10m, Currency.Usd)));
    }
}
