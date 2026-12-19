using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Payments.ViXanh;

/// <summary>
/// Lab 30 — VíXanh's model, nothing like SaoPay's: a JSON webhook, amounts in plain VND, a text status, our order id WITH
/// dashes, HMAC-SHA256 over a fixed list of fields, and its own acknowledgement. A second ACL, the same
/// <see cref="PaymentResult"/> on the inside: <see cref="RecordPaymentHandler"/> cannot tell the two providers apart.
/// </summary>
public static class ViXanhTranslator
{
    public static readonly string[] SignedFields = ["amount", "partnerRef", "status", "transId"];

    /// <summary>"amount=…&amp;partnerRef=…&amp;status=…&amp;transId=…", HMAC-SHA256, hex lower case.</summary>
    public static string Sign(IReadOnlyDictionary<string, string> fields, string secretKey) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secretKey),
            Encoding.UTF8.GetBytes(string.Join('&', SignedFields.Select(f => $"{f}={fields.GetValueOrDefault(f)}")))));

    internal static PaymentResult ToPaymentResult(IReadOnlyDictionary<string, string> fields)
    {
        var orderId = new OrderId(Guid.ParseExact(fields["partnerRef"], "D"));
        return fields["status"] switch
        {
            "SUCCESS" => new PaymentResult.Succeeded(
                orderId, Money.Vnd(decimal.Parse(fields["amount"], NumberStyles.None, CultureInfo.InvariantCulture)), fields["transId"]),
            "CANCELLED" => new PaymentResult.Declined(orderId, PaymentDeclineReason.CancelledByCustomer),
            "INSUFFICIENT_BALANCE" => new PaymentResult.Declined(orderId, PaymentDeclineReason.InsufficientFunds),
            _ => new PaymentResult.Declined(orderId, PaymentDeclineReason.Other),
        };
    }

    /// <summary>VíXanh's reply: returnCode 1 = handled, 2 = already handled, -1 = bad signature, 0 = anything else.</summary>
    internal static object ToAcknowledgement(Result outcome) =>
        outcome.IsSuccess
            ? new { returnCode = 1, returnMessage = "success" }
            : outcome.Error.Code switch
            {
                "payment.invalid_signature" => new { returnCode = -1, returnMessage = "invalid signature" },
                "order.not_awaiting_payment" => new { returnCode = 2, returnMessage = "already handled" },
                _ => new { returnCode = 0, returnMessage = outcome.Error.Message },
            };
}

/// <summary>Lab 30 — the FACADE of VíXanh's ACL: POST /api/v1/payments/vixanh/notifications (JSON).</summary>
public sealed class ViXanhWebhooks(ViXanhOptions options) : IPaymentNotificationChannel
{
    public string Provider => "vixanh";

    public Result<PaymentResult> Read(IReadOnlyDictionary<string, string> fields)
    {
        if (!fields.TryGetValue("signature", out var signature)
            || !CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(ViXanhTranslator.Sign(fields, options.SecretKey)),
                Encoding.ASCII.GetBytes(signature.ToLowerInvariant())))
            return PaymentErrors.InvalidSignature;

        if (ViXanhTranslator.SignedFields.FirstOrDefault(f => !fields.ContainsKey(f)) is { } missing)
            return PaymentErrors.Malformed($"{missing} is missing");

        try
        {
            return ViXanhTranslator.ToPaymentResult(fields);
        }
        catch (FormatException e)
        {
            return PaymentErrors.Malformed(e.Message);
        }
    }

    public object Acknowledge(Result outcome) => ViXanhTranslator.ToAcknowledgement(outcome);
}
