using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Ordering;

public sealed record CancelOrderCommand(Guid OrderId) : ICommand<Result>;

/// <summary>The shape of EVERY command handler: load the aggregate → ask it → save → dispatch its events.</summary>
public sealed class CancelOrderHandler(IOrderRepository orders, IDomainEventDispatcher events)
    : ICommandHandler<CancelOrderCommand, Result>
{
    // TODO Lab 14: load → order.Cancel() → save → dispatch events. Unknown order → OrderErrors.NotFound.
    public Task<Result> HandleAsync(CancelOrderCommand command, CancellationToken ct = default) =>
        throw new NotImplementedException("TODO Lab 14");
}
