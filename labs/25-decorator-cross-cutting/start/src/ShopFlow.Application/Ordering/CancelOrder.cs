using FluentValidation;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Application.Ordering;

public sealed record CancelOrderCommand(Guid OrderId) : ICommand<Result>;

/// <summary>The shape of EVERY command handler: load the aggregate → ask it → save → dispatch its events.</summary>
public sealed class CancelOrderHandler(IOrderRepository orders, IUnitOfWork unitOfWork)
    : ICommandHandler<CancelOrderCommand, Result>
{
    public async Task<Result> HandleAsync(CancelOrderCommand command, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(command.OrderId), ct);
        if (order is null) return OrderErrors.NotFound;

        var cancelled = order.Cancel();
        if (cancelled.IsFailure) return cancelled;

        await unitOfWork.SaveChangesAsync(ct);   // commit, then dispatch the recorded events (Lab 16)
        return Result.Success();
    }
}

public sealed class CancelOrderCommandValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderCommandValidator() => RuleFor(c => c.OrderId).NotEmpty();
}
