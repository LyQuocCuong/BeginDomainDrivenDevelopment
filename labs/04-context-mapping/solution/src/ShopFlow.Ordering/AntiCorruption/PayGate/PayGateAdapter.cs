using PayGate.Sdk;
using ShopFlow.Ordering.Payments;

namespace ShopFlow.Ordering.AntiCorruption.PayGate;

/// <summary>Anti-Corruption Layer, adapter part: implements Ordering's port by calling the vendor SDK.</summary>
public sealed class PayGateAdapter(PayGateClient client) : IPaymentGateway
{
    public PaymentResult Charge(Guid orderId, decimal amount)
    {
        var response = client.Pay(orderId.ToString("N"), PayGateTranslator.ToVendorAmount(amount));
        return PayGateTranslator.Translate(response);
    }
}
