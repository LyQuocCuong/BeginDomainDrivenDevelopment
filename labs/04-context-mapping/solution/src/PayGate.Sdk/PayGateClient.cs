namespace PayGate.Sdk;

// Vendor model: snake_case-ish names, amounts in "xu" (x100), opaque two-digit response codes.
public sealed class PayGateResponse
{
    public string vnp_ResponseCode { get; init; } = "";
    public string vnp_TransactionNo { get; init; } = "";
    public long vnp_Amount { get; init; }
    public string vnp_TxnRef { get; init; } = "";
}

/// <summary>
/// Fake gateway client. Response codes (from the vendor's PDF):
/// 00 success · 07 suspected fraud, money held · 11 payment timeout · 24 customer cancelled · 51 insufficient balance ·
/// 65 daily limit exceeded · 75 bank under maintenance · 99 other error.
/// </summary>
public sealed class PayGateClient(string scriptedResponseCode = "00")
{
    public PayGateResponse Pay(string txnRef, long amountTimes100) => new()
    {
        vnp_ResponseCode = scriptedResponseCode,
        vnp_TransactionNo = scriptedResponseCode == "00" ? "PG" + Random.Shared.Next(100000, 999999) : "",
        vnp_Amount = amountTimes100,
        vnp_TxnRef = txnRef,
    };
}
