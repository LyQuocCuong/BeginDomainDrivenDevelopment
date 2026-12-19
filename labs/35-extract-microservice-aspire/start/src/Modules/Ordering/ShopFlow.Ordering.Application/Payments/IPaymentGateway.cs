using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Application.Payments;

/// <summary>Port to the payment provider. Every call moves REAL money — calling it twice is a real loss.</summary>
public interface IPaymentGateway
{
    Task RefundAsync(OrderId orderId, Money amount, string reason, CancellationToken ct = default);
}

/// <summary>
/// Lab 25: the provider refused BEFORE doing anything (HTTP 503, connection refused) — nothing was paid out, so trying
/// again is safe. A timeout is NOT this: the money may already be on its way (see RetryingPaymentGateway).
/// </summary>
public sealed class PaymentGatewayUnavailableException(string message) : Exception(message);

/// <summary>
/// Lab 30: the provider answered and said NO (refund window closed, card account closed…). Retrying cannot help; a
/// person has to look at it. The provider's own code stays inside its ACL — the message is for humans.
/// </summary>
public sealed class PaymentRefusedException(string message) : Exception(message);
