using System.Globalization;
using ShopFlow.Ordering.Application.Payments;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Payments.SaoPay;

/// <summary>
/// Lab 30 — the FACADE of SaoPay's ACL for calls WE make: Ordering asks <see cref="IPaymentGateway"/> for a refund in
/// its own words (OrderId, Money, reason); this class builds SaoPay's request through the translator, sends it through
/// the adapter and turns SaoPay's answer back into "done" or one of OUR exceptions. The Lab 25 decorators (logging,
/// retry of <see cref="PaymentGatewayUnavailableException"/>) wrap it unchanged.
/// </summary>
public sealed class SaoPayPaymentGateway(SaoPayClient client, SaoPayOptions options, TimeProvider clock) : IPaymentGateway
{
    private static readonly TimeSpan VietnamTime = TimeSpan.FromHours(7);   // SaoPay's dates are local time, GMT+7

    public async Task RefundAsync(OrderId orderId, Money amount, string reason, CancellationToken ct = default)
    {
        var request = new SaoPayRefundRequest(
            RequestId: Guid.CreateVersion7(clock.GetUtcNow()).ToString("N"),
            Command: "refund",
            TmnCode: options.MerchantCode,
            TxnRef: SaoPayTranslator.ToTxnRef(orderId),
            Amount: SaoPayTranslator.ToSaoPayAmount(amount),
            OrderInfo: reason,
            CreateDate: clock.GetUtcNow().ToOffset(VietnamTime).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            SecureHash: "");

        SaoPayTranslator.EnsureRefunded(await client.RefundAsync(request, ct));
    }
}
