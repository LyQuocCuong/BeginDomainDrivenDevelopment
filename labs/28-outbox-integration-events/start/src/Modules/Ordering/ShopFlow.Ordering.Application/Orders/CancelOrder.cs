using ShopFlow.Ordering.Application.Abstractions;
using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;

namespace ShopFlow.Ordering.Application.Orders;

/// <summary>
/// Lab 26: a cancellation always says WHO asks — the customer (<paramref name="CustomerId"/>) or a support agent
/// (<paramref name="AgentId"/>). The overdue job has its own command (<see cref="CancelOverdueOrdersCommand"/>).
/// </summary>
public sealed record CancelOrderCommand(Guid OrderId, Guid? CustomerId = null, string? AgentId = null, string? Reason = null)
    : ICommand<Result>;

/// <summary>
/// Load → ask → save. The handler only turns "who asks" into the matching POLICY; whether that requester may cancel
/// this order is decided in the domain (Order + policy), the same way for every entry point.
/// </summary>
public sealed class CancelOrderHandler(IOrderRepository orders, IUnitOfWork unitOfWork)
    : ICommandHandler<CancelOrderCommand, Result>
{
    public async Task<Result> HandleAsync(CancelOrderCommand command, CancellationToken ct = default)
    {
        var order = await orders.GetAsync(new OrderId(command.OrderId), ct);
        if (order is null) return OrderErrors.NotFound;

        var cancelled = order.Cancel(PolicyFor(command));
        if (cancelled.IsFailure) return cancelled;

        await unitOfWork.SaveChangesAsync(ct);   // commit, then dispatch the recorded events (Lab 16)
        return Result.Success();
    }

    private static ICancellationPolicy PolicyFor(CancelOrderCommand command) =>
        command.CustomerId is { } customer
            ? new CustomerCancellation(new CustomerId(customer), command.Reason)
            : new SupportCancellation(command.AgentId!, command.Reason);   // the validator guarantees one of the two
}

public sealed class CancelOrderCommandValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderCommandValidator()
    {
        RuleFor(c => c.OrderId).NotEmpty();
        RuleFor(c => c.CustomerId).Must((command, customer) => (customer is not null) ^ !string.IsNullOrWhiteSpace(command.AgentId))
            .WithMessage("Say who is cancelling: customerId (the customer) or agentId (support) — exactly one.");
        RuleFor(c => c.CustomerId).NotEqual(Guid.Empty);
        RuleFor(c => c.AgentId).MaximumLength(50);
        RuleFor(c => c.Reason).MaximumLength(200);
    }
}
