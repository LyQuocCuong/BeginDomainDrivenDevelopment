using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;

namespace ShopFlow.Ordering.Application.Fulfilment;

public enum FulfilmentCancellation { OutOfStock, PaymentOverdue }

/// <summary>Lab 31: the fulfilment process cancels the order — a COMPENSATION, through the same <c>Order.Cancel</c> as everyone.</summary>
public sealed record CancelOrderForFulfilmentCommand(Guid OrderId, FulfilmentCancellation Why, string Detail = "") : ICommand<Result>;

/// <summary>
/// The policy still has the last word: a payment deadline that fires while the payment is being recorded finds a PAID
/// order, and the cancellation is refused (the process then waits for the payment). Cancelling an already cancelled
/// order counts as done — a redelivered message must not fail the process.
/// </summary>
public sealed class CancelOrderForFulfilmentHandler(IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<CancelOrderForFulfilmentCommand, Result>
{
    public async Task<Result> HandleAsync(CancelOrderForFulfilmentCommand command, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(command.OrderId), ct);
        if (order is null) return OrderErrors.NotFound;

        ICancellationPolicy policy = command.Why switch
        {
            FulfilmentCancellation.OutOfStock => new OutOfStockCancellation(command.Detail),
            _ => new OverduePaymentCancellation(clock.GetUtcNow()),
        };

        var cancelled = order.Cancel(policy);
        if (cancelled.IsFailure)
            return cancelled.Error == OrderErrors.AlreadyCancelled ? Result.Success() : cancelled;

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed class CancelOrderForFulfilmentCommandValidator : AbstractValidator<CancelOrderForFulfilmentCommand>
{
    public CancelOrderForFulfilmentCommandValidator() => RuleFor(c => c.OrderId).NotEmpty();
}
