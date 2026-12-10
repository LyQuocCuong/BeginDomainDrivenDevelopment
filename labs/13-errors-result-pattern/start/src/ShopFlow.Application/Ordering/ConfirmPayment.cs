using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Application.Ordering;

public sealed record ConfirmPaymentCommand(Guid OrderId, decimal AmountReceived);

public sealed class ConfirmPaymentHandler(IOrderRepository orders, IDomainEventDispatcher events)
{
    public async Task<Result> HandleAsync(ConfirmPaymentCommand command, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(command.OrderId), ct);
        if (order is null) throw new DomainException(OrderErrors.NotFound.Message); // TODO Lab 13: return the error instead of throwing

        var paid = order.ConfirmPayment(new Money(command.AmountReceived, order.Currency));
        if (paid.IsFailure) return paid;

        await orders.SaveChangesAsync(ct);
        await events.DispatchAsync(order.PullDomainEvents(), ct);
        return Result.Success();
    }
}
