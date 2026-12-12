using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Application.Payments;

/// <summary>Port to the payment provider. Every call moves REAL money — calling it twice is a real loss.</summary>
public interface IPaymentGateway
{
    Task RefundAsync(OrderId orderId, Money amount, string reason, CancellationToken ct = default);
}
