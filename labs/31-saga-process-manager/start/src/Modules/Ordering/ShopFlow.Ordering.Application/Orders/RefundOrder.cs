using ShopFlow.Ordering.Application.Abstractions;
using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Application.Orders;

/// <summary>Customer service gives back part or all of a paid order (ticket SF-1401).</summary>
public sealed record RefundOrderCommand(Guid OrderId, decimal Amount, string Reason) : ICommand<Result>;

public sealed class RefundOrderHandler(IOrderRepository orders, IUnitOfWork unitOfWork) : ICommandHandler<RefundOrderCommand, Result>
{
    public async Task<Result> HandleAsync(RefundOrderCommand command, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(command.OrderId), ct);
        if (order is null) return OrderErrors.NotFound;

        var refunded = order.Refund(new Money(command.Amount, order.Currency), command.Reason);
        if (refunded.IsFailure) return refunded;

        await unitOfWork.SaveChangesAsync(ct);   // may throw ConcurrencyConflictException → 409 (Lab 18)
        return Result.Success();
    }
}

public sealed class RefundOrderCommandValidator : AbstractValidator<RefundOrderCommand>
{
    public RefundOrderCommandValidator()
    {
        RuleFor(c => c.OrderId).NotEmpty();
        RuleFor(c => c.Amount).GreaterThan(0m);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(200);
    }
}
