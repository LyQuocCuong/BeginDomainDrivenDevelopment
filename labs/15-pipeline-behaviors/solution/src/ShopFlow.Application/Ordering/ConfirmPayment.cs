using FluentValidation;
using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Ordering;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Application.Ordering;

public sealed record ConfirmPaymentCommand(Guid OrderId, decimal AmountReceived) : ICommand<Result>;

public sealed class ConfirmPaymentHandler(IOrderRepository orders, IDomainEventDispatcher events)
    : ICommandHandler<ConfirmPaymentCommand, Result>
{
    public async Task<Result> HandleAsync(ConfirmPaymentCommand command, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(command.OrderId), ct);
        if (order is null) return OrderErrors.NotFound;

        var paid = order.ConfirmPayment(new Money(command.AmountReceived, order.Currency));
        if (paid.IsFailure) return paid;

        await orders.SaveChangesAsync(ct);
        await events.DispatchAsync(order.PullDomainEvents(), ct);
        return Result.Success();
    }
}

public sealed class ConfirmPaymentCommandValidator : AbstractValidator<ConfirmPaymentCommand>
{
    public ConfirmPaymentCommandValidator()
    {
        RuleFor(c => c.OrderId).NotEmpty();
        RuleFor(c => c.AmountReceived).GreaterThan(0m);
    }
}
