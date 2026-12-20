using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Ordering.Application.Payments;

/// <summary>
/// Lab 30 — the FACADE of one payment provider's Anti-Corruption Layer, for the notifications it pushes to us (IPN /
/// webhook). Both directions are translated here: the provider's raw fields → <see cref="PaymentResult"/>, and our
/// outcome → the acknowledgement THIS provider expects (otherwise it keeps re-sending the notification).
/// The endpoint passes the fields through untouched; it does not know what they mean.
/// </summary>
public interface IPaymentNotificationChannel
{
    /// <summary>The provider's name in the URL: /api/v1/payments/{provider}/notifications.</summary>
    string Provider { get; }

    /// <summary>Verifies the signature and translates. A failure means the notification never reaches an order.</summary>
    Result<PaymentResult> Read(IReadOnlyDictionary<string, string> fields);

    /// <summary>The body the provider expects back, for the outcome of reading AND recording the notification.</summary>
    object Acknowledge(Result outcome);
}
