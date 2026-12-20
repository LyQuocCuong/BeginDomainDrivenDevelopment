using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure.Payments.SaoPay;
using ShopFlow.Ordering.Infrastructure.Payments.ViXanh;

namespace ShopFlow.Ordering.Application.Tests.Payments;

/// <summary>
/// Lab 30: notifications as the providers would send them — built and signed from THEIR documentation, with test
/// secrets (never a real key). What SaoPay and VíXanh send for the same payment of 150 000 ₫ looks nothing alike.
/// </summary>
internal static class ProviderMessages
{
    public static readonly SaoPayOptions SaoPay = new("SHOPFLOW01", "saopay-test-secret");
    public static readonly ViXanhOptions ViXanh = new("vixanh-test-secret");

    public static Dictionary<string, string> SaoPayIpn(OrderId orderId, string amountTimes100, string responseCode = "00",
        string merchant = "SHOPFLOW01", string secret = "saopay-test-secret")
    {
        var fields = new Dictionary<string, string>
        {
            ["sp_TmnCode"] = merchant,
            ["sp_TxnRef"] = orderId.Value.ToString("N"),
            ["sp_Amount"] = amountTimes100,
            ["sp_ResponseCode"] = responseCode,
            ["sp_TransactionNo"] = "14422574",
            ["sp_PayDate"] = "20261217093000",
            ["sp_OrderInfo"] = "Thanh toan don hang",
        };
        fields[SaoPaySignature.HashField] = SaoPaySignature.Sign(fields, secret);
        return fields;
    }

    public static Dictionary<string, string> ViXanhWebhook(OrderId orderId, string amount, string status = "SUCCESS",
        string secret = "vixanh-test-secret")
    {
        var fields = new Dictionary<string, string>
        {
            ["partnerRef"] = orderId.Value.ToString("D"),
            ["amount"] = amount,
            ["status"] = status,
            ["transId"] = "VX-2026-0042",
        };
        fields["signature"] = ViXanhTranslator.Sign(fields, secret);
        return fields;
    }
}
