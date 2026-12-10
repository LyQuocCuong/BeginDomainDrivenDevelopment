using ShopFlow.Application.Common;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Application.Ordering;

public sealed record ConfirmPaymentCommand(Guid OrderId, decimal AmountReceived);

public sealed class ConfirmPaymentHandler(IOrderRepository orders, IDomainEventDispatcher events)
{
    /// <returns>false when the order does not exist.</returns>
    public async Task<bool> HandleAsync(ConfirmPaymentCommand command, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(command.OrderId), ct);
        if (order is null) return false;

        order.ConfirmPayment(new Money(command.AmountReceived, order.Currency));
        await orders.SaveChangesAsync(ct);
        await events.DispatchAsync(order.PullDomainEvents(), ct);
        return true;
    }
}
