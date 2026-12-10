using PayGate.Sdk;
using ShopFlow.Ordering.AntiCorruption.PayGate;
using ShopFlow.Ordering.Payments;

namespace ShopFlow.Ordering.Tests;

public class PayGateTranslatorTests
{
    [Theory]
    [InlineData("00", PaymentOutcome.Approved)]
    [InlineData("07", PaymentOutcome.HeldForReview)]
    [InlineData("11", PaymentOutcome.Expired)]
    [InlineData("24", PaymentOutcome.CancelledByCustomer)]
    [InlineData("51", PaymentOutcome.InsufficientFunds)]
    [InlineData("65", PaymentOutcome.LimitExceeded)]
    [InlineData("75", PaymentOutcome.ProviderUnavailable)]
    [InlineData("42", PaymentOutcome.Failed)] // unknown code from a future SDK version
    public void Vendor_codes_are_translated_into_ordering_outcomes(string code, PaymentOutcome expected)
    {
        var response = new PayGateResponse { vnp_ResponseCode = code, vnp_Amount = 2_500_000_000 };

        PayGateTranslator.Translate(response).Outcome.ShouldBe(expected);
    }

    [Fact]
    public void Vendor_amounts_in_hundredths_become_money()
    {
        PayGateTranslator.FromVendorAmount(2_500_000_000).ShouldBe(25_000_000m);
        PayGateTranslator.ToVendorAmount(25_000_000m).ShouldBe(2_500_000_000);
    }
}
