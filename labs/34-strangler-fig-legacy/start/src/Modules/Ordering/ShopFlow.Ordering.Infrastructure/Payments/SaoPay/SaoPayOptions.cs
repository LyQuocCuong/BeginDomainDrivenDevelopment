namespace ShopFlow.Ordering.Infrastructure.Payments.SaoPay;

/// <summary>
/// Lab 30: ShopFlow's merchant account at SaoPay (a fictional Vietnamese payment gateway). <paramref name="ApiBaseUrl"/>
/// is only needed to CALL SaoPay (refunds); notifications only need the code and the secret.
/// </summary>
public sealed record SaoPayOptions(string MerchantCode, string SecretKey, Uri? ApiBaseUrl = null);
