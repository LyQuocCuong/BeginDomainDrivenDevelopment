using ShopFlow.Ordering.Application.Abstractions;
using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Application.Orders;

public sealed record ConfirmPaymentCommand(Guid OrderId, decimal AmountReceived) : ICommand<Result>;

public sealed class ConfirmPaymentHandler(IOrderRepository orders, IUnitOfWork unitOfWork)
    : ICommandHandler<ConfirmPaymentCommand, Result>
{
    public async Task<Result> HandleAsync(ConfirmPaymentCommand command, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(command.OrderId), ct);
        if (order is null) return OrderErrors.NotFound;

        var paid = order.ConfirmPayment(new Money(command.AmountReceived, order.Currency));
        if (paid.IsFailure) return paid;

        await unitOfWork.SaveChangesAsync(ct);   // commit, then dispatch the recorded events (Lab 16)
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
