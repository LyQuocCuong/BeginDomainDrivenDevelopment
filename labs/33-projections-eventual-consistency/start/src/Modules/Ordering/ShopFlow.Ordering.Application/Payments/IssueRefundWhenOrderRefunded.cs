using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Application.Payments;

/// <summary>After the refund is COMMITTED on the order, the money is sent back through the payment provider.</summary>
public sealed class IssueRefundWhenOrderRefunded(IPaymentGateway payments) : IDomainEventHandler<OrderRefunded>
{
    public Task HandleAsync(OrderRefunded domainEvent, CancellationToken ct = default) =>
        payments.RefundAsync(domainEvent.OrderId, domainEvent.Amount, domainEvent.Reason, ct);
}
