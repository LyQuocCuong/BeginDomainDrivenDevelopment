using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Application.Payments;

/// <summary>
/// Lab 30 — what a payment provider told us, in OUR words. Every provider speaks its own language ("00", "SUCCESS",
/// amounts x100, HMAC signatures, field names like sp_TxnRef); its Anti-Corruption Layer translates that into this
/// model and nothing else crosses the line. Ordering's use cases never see a provider code.
/// </summary>
public abstract record PaymentResult(OrderId OrderId)
{
    /// <summary>The customer paid <paramref name="Amount"/>; <paramref name="ProviderReference"/> is the provider's transaction id.</summary>
    public sealed record Succeeded(OrderId OrderId, Money Amount, string ProviderReference) : PaymentResult(OrderId);

    /// <summary>No money moved. The order keeps waiting for a payment (the customer may try again).</summary>
    public sealed record Declined(OrderId OrderId, PaymentDeclineReason Reason) : PaymentResult(OrderId);
}

/// <summary>Why a payment did not go through — the reasons ShopFlow acts on, not the provider's list of codes.</summary>
public enum PaymentDeclineReason
{
    CancelledByCustomer,
    InsufficientFunds,
    SuspectedFraud,
    Other,
}

/// <summary>Errors of a provider notification that never reached the order.</summary>
public static class PaymentErrors
{
    /// <summary>The message was not signed by the provider: anyone could have sent it.</summary>
    public static readonly Error InvalidSignature =
        Error.Validation("payment.invalid_signature", "The notification is not signed by the payment provider.");

    public static Error Malformed(string detail) =>
        Error.Validation("payment.malformed_notification", $"The notification cannot be read: {detail}");
}
