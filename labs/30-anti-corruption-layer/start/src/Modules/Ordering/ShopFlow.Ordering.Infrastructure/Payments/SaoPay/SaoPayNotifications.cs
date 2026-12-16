using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Payments;

namespace ShopFlow.Ordering.Infrastructure.Payments.SaoPay;

/// <summary>
/// Lab 30 — the FACADE of SaoPay's ACL for its IPN: one call in (raw fields), ShopFlow's model out. Order of checks:
/// signature first (an unsigned message is not even parsed), then our merchant code, then translation.
/// </summary>
public sealed class SaoPayNotifications(SaoPayOptions options) : IPaymentNotificationChannel
{
    public string Provider => "saopay";

    public Result<PaymentResult> Read(IReadOnlyDictionary<string, string> fields)
    {
        // TODO Lab 30 (4/5): FIRST check the signature (SaoPaySignature.IsValid with options.SecretKey) and return
        // PaymentErrors.InvalidSignature when it is wrong — before reading any other field.

        if (SaoPayNotification.RequiredFields.FirstOrDefault(f => !fields.ContainsKey(f)) is { } missing)
            return PaymentErrors.Malformed($"{missing} is missing");

        var notification = SaoPayNotification.From(fields);
        if (notification.TmnCode != options.MerchantCode)
            return PaymentErrors.Malformed("the notification is for another merchant");

        try
        {
            return SaoPayTranslator.ToPaymentResult(notification);
        }
        catch (FormatException e)
        {
            return PaymentErrors.Malformed(e.Message);
        }
    }

    public object Acknowledge(Result outcome) => SaoPayTranslator.ToAcknowledgement(outcome);
}
