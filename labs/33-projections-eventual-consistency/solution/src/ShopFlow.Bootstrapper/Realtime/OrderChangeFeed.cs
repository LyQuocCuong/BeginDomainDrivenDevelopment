using System.Threading.Channels;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Bootstrapper.Realtime;

/// <summary>
/// Lab 33: ids of orders that changed, waiting to be announced. In memory on purpose — if the process dies, the browsers lose
/// their connection too, and reload when they are back. Something that must not be lost goes through the outbox (Lab 28).
/// </summary>
public sealed class OrderChangeFeed
{
    private readonly Channel<Guid> _changed =
        Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<Guid> Reader => _changed.Reader;

    /// <summary>Never waits and never fails: the use case that changed the order must not pay for the grids.</summary>
    public void Report(OrderId order) => _changed.Writer.TryWrite(order.Value);
}

/// <summary>
/// Every domain event of an order still arrives here, one by one and after the commit: 100 orders changed = 100 facts, and
/// that is correct. Turning them into a few messages is not the domain's business — see <see cref="OrderChangeBroadcaster"/>.
/// </summary>
public sealed class ReportOrderChange(OrderChangeFeed feed) :
    IDomainEventHandler<OrderPlaced>, IDomainEventHandler<OrderPaid>, IDomainEventHandler<OrderPacked>,
    IDomainEventHandler<OrderShipped>, IDomainEventHandler<OrderDelivered>, IDomainEventHandler<OrderCancelled>,
    IDomainEventHandler<OrderReturnRequested>, IDomainEventHandler<OrderReturnRejected>, IDomainEventHandler<OrderReturned>,
    IDomainEventHandler<OrderRefunded>
{
    public Task HandleAsync(OrderPlaced e, CancellationToken ct = default) => Report(e.OrderId);
    public Task HandleAsync(OrderPaid e, CancellationToken ct = default) => Report(e.OrderId);
    public Task HandleAsync(OrderPacked e, CancellationToken ct = default) => Report(e.OrderId);
    public Task HandleAsync(OrderShipped e, CancellationToken ct = default) => Report(e.OrderId);
    public Task HandleAsync(OrderDelivered e, CancellationToken ct = default) => Report(e.OrderId);
    public Task HandleAsync(OrderCancelled e, CancellationToken ct = default) => Report(e.OrderId);
    public Task HandleAsync(OrderReturnRequested e, CancellationToken ct = default) => Report(e.OrderId);
    public Task HandleAsync(OrderReturnRejected e, CancellationToken ct = default) => Report(e.OrderId);
    public Task HandleAsync(OrderReturned e, CancellationToken ct = default) => Report(e.OrderId);
    public Task HandleAsync(OrderRefunded e, CancellationToken ct = default) => Report(e.OrderId);

    private Task Report(OrderId order)
    {
        feed.Report(order);
        return Task.CompletedTask;
    }
}
