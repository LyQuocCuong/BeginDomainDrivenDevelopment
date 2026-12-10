using FluentValidation;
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
    public async Task<Result> HandleAsync(CancelOrderCommand command, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(command.OrderId), ct);
        if (order is null) return OrderErrors.NotFound;

        var cancelled = order.Cancel();
        if (cancelled.IsFailure) return cancelled;

        await orders.SaveChangesAsync(ct);
        await events.DispatchAsync(order.PullDomainEvents(), ct);
        return Result.Success();
    }
}

public sealed class CancelOrderCommandValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderCommandValidator() => RuleFor(c => c.OrderId).NotEmpty();
}
