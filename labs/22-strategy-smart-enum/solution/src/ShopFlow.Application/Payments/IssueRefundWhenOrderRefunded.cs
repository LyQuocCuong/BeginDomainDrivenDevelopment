using ShopFlow.Application.Common;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Payments;

/// <summary>After the refund is COMMITTED on the order, the money is sent back through the payment provider.</summary>
public sealed class IssueRefundWhenOrderRefunded(IPaymentGateway payments) : IDomainEventHandler<OrderRefunded>
{
    public Task HandleAsync(OrderRefunded domainEvent, CancellationToken ct = default) =>
        payments.RefundAsync(domainEvent.OrderId, domainEvent.Amount, domainEvent.Reason, ct);
}
