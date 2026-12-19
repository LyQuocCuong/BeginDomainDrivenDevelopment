using ShopFlow.Ordering.Application.Abstractions;
using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;

namespace ShopFlow.Ordering.Application.Orders;

/// <summary>Lab 26: run by a scheduler (every hour) — cancels orders whose payment never came.</summary>
public sealed record CancelOverdueOrdersCommand(int MaxOrders = 100) : ICommand<OverdueCancellationReport>;

public sealed record OverdueCancellationReport(IReadOnlyList<Guid> Cancelled, IReadOnlyList<Guid> Skipped);

/// <summary>
/// The corrective policy promised in Lab 09. The QUERY only finds candidates quickly (SQL, read side); the POLICY in the
/// domain decides, order by order — the same <see cref="Order.Cancel"/> every other entry point goes through.
/// One order = one transaction (Lab 09): a failure on one order never undoes another.
/// </summary>
public sealed class CancelOverdueOrdersHandler(IOrderReadModel readModel, IOrderRepository orders, IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<CancelOverdueOrdersCommand, OverdueCancellationReport>
{
    public async Task<OverdueCancellationReport> HandleAsync(CancelOverdueOrdersCommand command, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var policy = new OverduePaymentCancellation(now);
        var candidates = await readModel.AwaitingPaymentPlacedBeforeAsync(
            now - OverduePaymentCancellation.PaymentWindow, command.MaxOrders, ct);

        List<Guid> cancelled = [], skipped = [];
        foreach (var id in candidates)
        {
            var order = await orders.GetAsync(new OrderId(id), ct);
            if (order is null || order.Cancel(policy).IsFailure)
            {
                skipped.Add(id);   // paid or cancelled since the query ran: the policy has the last word
                continue;
            }
            await unitOfWork.SaveChangesAsync(ct);
            cancelled.Add(id);
        }
        return new OverdueCancellationReport(cancelled, skipped);
    }
}

public sealed class CancelOverdueOrdersCommandValidator : AbstractValidator<CancelOverdueOrdersCommand>
{
    public CancelOverdueOrdersCommandValidator() => RuleFor(c => c.MaxOrders).InclusiveBetween(1, 500);
}
