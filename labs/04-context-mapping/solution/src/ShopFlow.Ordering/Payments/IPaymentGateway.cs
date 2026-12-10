namespace ShopFlow.Ordering.Payments;

/// <summary>What Ordering needs from "a payment provider", in Ordering's own words. No vendor types here.</summary>
public interface IPaymentGateway
{
    PaymentResult Charge(Guid orderId, decimal amount);
}

public enum PaymentOutcome
{
    Approved,
    CancelledByCustomer,
    InsufficientFunds,
    LimitExceeded,
    HeldForReview,
    Expired,
    ProviderUnavailable,
    Failed,
}

public sealed record PaymentResult(PaymentOutcome Outcome, decimal Amount, string? ProviderReference = null)
{
    public bool IsApproved => Outcome == PaymentOutcome.Approved;

    /// <summary>The customer may simply try again later (not a decision about the customer).</summary>
    public bool IsRetryable => Outcome is PaymentOutcome.Expired or PaymentOutcome.ProviderUnavailable;
}
