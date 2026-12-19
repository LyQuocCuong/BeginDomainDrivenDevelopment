using System.Globalization;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Payments.SaoPay;

/// <summary>
/// Lab 30 — the TRANSLATOR of SaoPay's Anti-Corruption Layer: the ONLY place that knows "00" means paid, that amounts
/// are VND x100, that sp_TxnRef is our order id without dashes, and which RspCode SaoPay wants back. Pure functions —
/// tested on their own, no HTTP, no database.
/// </summary>
public static class SaoPayTranslator
{
    // SaoPay's response codes (its documentation, "Bảng mã lỗi"). Only the ones ShopFlow acts on differently are named.
    private const string Success = "00";
    private const string SuspectedFraud = "07";
    private const string CancelledByCustomer = "24";
    private const string InsufficientFunds = "51";
    private const string RefundAlreadyProcessed = "94";
    private static readonly string[] Unavailable = ["75", "91", "99"];   // bank busy / timeout at the bank / maintenance

    // ---- amounts: SaoPay counts in VND x 100, as an integer string ----

    public static string ToSaoPayAmount(Money amount) =>
        amount.Currency == Currency.Vnd
            ? decimal.ToInt64(amount.Amount * 100).ToString(CultureInfo.InvariantCulture)
            : throw new ArgumentException($"SaoPay only takes VND, not {amount.Currency}.", nameof(amount));

    public static Money FromSaoPayAmount(string amount) =>
        Money.Vnd(long.Parse(amount, NumberStyles.None, CultureInfo.InvariantCulture) / 100m);

    // ---- identifiers: sp_TxnRef is our order id, 32 hex digits ----

    public static string ToTxnRef(OrderId orderId) => orderId.Value.ToString("N");

    public static OrderId FromTxnRef(string txnRef) => new(Guid.ParseExact(txnRef, "N"));

    // ---- inbound: notification → PaymentResult ----

    internal static PaymentResult ToPaymentResult(SaoPayNotification notification)
    {
        var orderId = FromTxnRef(notification.TxnRef);
        return notification.ResponseCode switch
        {
            Success => new PaymentResult.Succeeded(orderId, FromSaoPayAmount(notification.Amount), notification.TransactionNo),
            CancelledByCustomer => new PaymentResult.Declined(orderId, PaymentDeclineReason.CancelledByCustomer),
            InsufficientFunds => new PaymentResult.Declined(orderId, PaymentDeclineReason.InsufficientFunds),
            SuspectedFraud => new PaymentResult.Declined(orderId, PaymentDeclineReason.SuspectedFraud),
            _ => new PaymentResult.Declined(orderId, PaymentDeclineReason.Other),
        };
    }

    // ---- outbound: our outcome → the acknowledgement SaoPay expects ----

    internal static SaoPayAcknowledgement ToAcknowledgement(Result outcome) =>
        outcome.IsSuccess
            ? new("00", "Confirm Success")
            : outcome.Error.Code switch
            {
                "payment.invalid_signature" => new("97", "Invalid signature"),
                "payment.malformed_notification" => new("99", "Invalid request"),
                "order.not_found" => new("01", "Order not found"),
                "order.amount_mismatch" => new("04", "Invalid amount"),
                "order.not_awaiting_payment" => new("02", "Order already confirmed"),
                _ => new("99", "Unknown error"),
            };

    // ---- refunds: SaoPay's answer → nothing (done) or one of OUR exceptions ----

    internal static void EnsureRefunded(SaoPayRefundResponse response)
    {
        if (response.ResponseCode is Success or RefundAlreadyProcessed)   // "94": same request id seen before — already paid out
            return;
        if (Unavailable.Contains(response.ResponseCode))
            throw new PaymentGatewayUnavailableException($"SaoPay cannot refund right now: {response.Message}");
        throw new PaymentRefusedException($"SaoPay refused the refund: {response.Message}");
    }
}
