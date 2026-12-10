using PayGate.Sdk;
using ShopFlow.Ordering.Payments;

namespace ShopFlow.Ordering.AntiCorruption.PayGate;

/// <summary>
/// Anti-Corruption Layer, translation part: vendor codes and units in, Ordering concepts out.
/// The vendor's vocabulary ("vnp_ResponseCode", "24", amounts x100) stops here.
/// </summary>
public static class PayGateTranslator
{
    public static long ToVendorAmount(decimal amount) => (long)decimal.Round(amount * 100, MidpointRounding.AwayFromZero);

    public static decimal FromVendorAmount(long amount) => amount / 100m;

    public static PaymentResult Translate(PayGateResponse response)
    {
        var outcome = response.vnp_ResponseCode switch
        {
            "00" => PaymentOutcome.Approved,
            "07" => PaymentOutcome.HeldForReview,
            "11" => PaymentOutcome.Expired,
            "24" => PaymentOutcome.CancelledByCustomer,
            "51" => PaymentOutcome.InsufficientFunds,
            "65" => PaymentOutcome.LimitExceeded,
            "75" => PaymentOutcome.ProviderUnavailable,
            _ => PaymentOutcome.Failed,
        };

        var reference = string.IsNullOrEmpty(response.vnp_TransactionNo) ? null : response.vnp_TransactionNo;
        return new PaymentResult(outcome, FromVendorAmount(response.vnp_Amount), reference);
    }
}
