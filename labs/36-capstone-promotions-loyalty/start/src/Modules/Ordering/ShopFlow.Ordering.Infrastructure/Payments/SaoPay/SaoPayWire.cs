using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace ShopFlow.Ordering.Infrastructure.Payments.SaoPay;

// Lab 30 — SaoPay's OWN model, exactly as its API documentation describes it. Nothing outside this folder uses these
// types: the translator turns them into ShopFlow's PaymentResult / Money / OrderId (and back).

/// <summary>An IPN: SaoPay calls GET /api/v1/payments/saopay/notifications?sp_…=… when a payment ends.</summary>
internal sealed record SaoPayNotification(
    string TmnCode, string TxnRef, string Amount, string ResponseCode, string TransactionNo, string PayDate)
{
    public static readonly string[] RequiredFields =
        ["sp_TmnCode", "sp_TxnRef", "sp_Amount", "sp_ResponseCode", "sp_TransactionNo", "sp_PayDate"];

    public static SaoPayNotification From(IReadOnlyDictionary<string, string> fields) => new(
        fields["sp_TmnCode"], fields["sp_TxnRef"], fields["sp_Amount"], fields["sp_ResponseCode"],
        fields["sp_TransactionNo"], fields["sp_PayDate"]);
}

/// <summary>What SaoPay expects back from an IPN — otherwise it re-sends it (up to 10 times, says its documentation).</summary>
public sealed record SaoPayAcknowledgement(string RspCode, string Message);

/// <summary>POST {ApiBaseUrl}/merchant/refund — every field is a string, the amount in VND x100.</summary>
internal sealed record SaoPayRefundRequest(
    [property: JsonPropertyName("sp_RequestId")] string RequestId,
    [property: JsonPropertyName("sp_Command")] string Command,
    [property: JsonPropertyName("sp_TmnCode")] string TmnCode,
    [property: JsonPropertyName("sp_TxnRef")] string TxnRef,
    [property: JsonPropertyName("sp_Amount")] string Amount,
    [property: JsonPropertyName("sp_OrderInfo")] string OrderInfo,
    [property: JsonPropertyName("sp_CreateDate")] string CreateDate,
    [property: JsonPropertyName("sp_SecureHash")] string SecureHash)
{
    public IEnumerable<KeyValuePair<string, string>> SignedFields() =>
    [
        new("sp_RequestId", RequestId), new("sp_Command", Command), new("sp_TmnCode", TmnCode), new("sp_TxnRef", TxnRef),
        new("sp_Amount", Amount), new("sp_OrderInfo", OrderInfo), new("sp_CreateDate", CreateDate),
    ];
}

internal sealed record SaoPayRefundResponse(
    [property: JsonPropertyName("sp_ResponseCode")] string ResponseCode,
    [property: JsonPropertyName("sp_Message")] string? Message);

/// <summary>
/// SaoPay's signature: HMAC-SHA512 (merchant secret) over the sp_ fields — sp_SecureHash excluded, empty values skipped —
/// sorted by name (ordinal) and joined as URL-encoded "name=value" pairs with "&amp;". Hex, lower case.
/// </summary>
public static class SaoPaySignature
{
    public const string HashField = "sp_SecureHash";

    public static string Sign(IEnumerable<KeyValuePair<string, string>> fields, string secretKey)
    {
        var data = string.Join('&', fields
            .Where(f => f.Key.StartsWith("sp_", StringComparison.Ordinal) && f.Key != HashField && !string.IsNullOrEmpty(f.Value))
            .OrderBy(f => f.Key, StringComparer.Ordinal)
            .Select(f => $"{f.Key}={Uri.EscapeDataString(f.Value)}"));
        return Convert.ToHexStringLower(HMACSHA512.HashData(Encoding.UTF8.GetBytes(secretKey), Encoding.UTF8.GetBytes(data)));
    }

    public static bool IsValid(IReadOnlyDictionary<string, string> fields, string secretKey) =>
        fields.TryGetValue(HashField, out var received)
        && CryptographicOperations.FixedTimeEquals(                 // constant time: no timing hints for an attacker
            Encoding.ASCII.GetBytes(Sign(fields, secretKey)), Encoding.ASCII.GetBytes(received.ToLowerInvariant()));
}
