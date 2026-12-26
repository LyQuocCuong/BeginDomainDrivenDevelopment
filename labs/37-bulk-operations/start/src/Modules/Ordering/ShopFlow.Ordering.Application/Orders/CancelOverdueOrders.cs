using ShopFlow.Ordering.Application.Abstractions;
using FluentValidation;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;

namespace ShopFlow.Ordering.Application.Orders;

/// <summary>Lab 26: run by a scheduler (every hour) — cancels orders whose payment never came.</summary>
public sealed record CancelOverdueOrdersCommand(int MaxOrders = 100) : ICommand<OverdueCancellationReport>;

public sealed record OverdueCancellationReport(IReadOnlyList<Guid> Cancelled, IReadOnlyList<Guid> Skipped);

/// <summary>
/// The corrective policy promised in Lab 09. Until Lab 36 this handler loaded and saved the orders one by one: 5 000
/// overdue orders were 10 000 round trips. Lab 37: the same DOMAIN decision for every order, but the database is asked
/// once per chunk instead of once per order.
/// </summary>
public sealed class CancelOverdueOrdersHandler(IOrderReadModel readModel, IIsolatedDispatcher dispatcher, TimeProvider clock)
    : ICommandHandler<CancelOverdueOrdersCommand, OverdueCancellationReport>
{
    /// <summary>Big enough to save round trips, small enough to keep locks short and a rollback cheap.</summary>
    public const int ChunkSize = 100;

    public async Task<OverdueCancellationReport> HandleAsync(CancelOverdueOrdersCommand command, CancellationToken ct = default)
    {
        var candidates = await readModel.AwaitingPaymentPlacedBeforeAsync(
            clock.GetUtcNow() - OverduePaymentCancellation.PaymentWindow, command.MaxOrders, ct);

        var outcomes = await dispatcher.SendInChunksAsync(candidates, ChunkSize, ids => new CancelOverdueChunkCommand(ids), ct);

        // A chunk that failed was rolled back: none of its orders is cancelled. The next run finds them again.
        return new OverdueCancellationReport(
            [.. outcomes.SelectMany(o => o.Outcome.IsSuccess ? o.Outcome.Value.Cancelled : [])],
            [.. outcomes.SelectMany(o => o.Outcome.IsSuccess ? o.Outcome.Value.Skipped : o.Items)]);
    }
}

/// <summary>Lab 37: up to one chunk of overdue orders, cancelled in ONE transaction.</summary>
public sealed record CancelOverdueChunkCommand(IReadOnlyList<Guid> OrderIds) : ICommand<Result<OverdueCancellationReport>>;

/// <summary>
/// One query loads the chunk, the DOMAIN decides order by order — the same <see cref="Order.Cancel"/> every other entry
/// point goes through — and one save writes them all. Every order still raises its own OrderCancelled: its stock must be
/// released, whatever way it was cancelled.
/// Several aggregates in one transaction bends Lab 09's rule. It is allowed here because no invariant spans them: the
/// chunk is only a cheaper way to do independent things.
/// </summary>
public sealed class CancelOverdueChunkHandler(IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<CancelOverdueChunkCommand, Result<OverdueCancellationReport>>
{
    public async Task<Result<OverdueCancellationReport>> HandleAsync(CancelOverdueChunkCommand command, CancellationToken ct = default)
    {
        var policy = new OverduePaymentCancellation(clock.GetUtcNow());

        // TODO Lab 37 (3): this is still Lab 36 — a SELECT and a transaction PER ORDER. Load the chunk with one
        //   GetManyAsync, let the policy decide order by order, and save once at the end.
        List<Guid> cancelled = [];
        foreach (var id in command.OrderIds)
        {
            var order = await orders.GetAsync(new OrderId(id), ct);
            if (order is null || order.Cancel(policy).IsFailure) continue;
            await unitOfWork.SaveChangesAsync(ct);
            cancelled.Add(id);
        }

        return new OverdueCancellationReport(cancelled, [.. command.OrderIds.Except(cancelled)]);
    }
}

public sealed class CancelOverdueOrdersCommandValidator : AbstractValidator<CancelOverdueOrdersCommand>
{
    public CancelOverdueOrdersCommandValidator() => RuleFor(c => c.MaxOrders).InclusiveBetween(1, 10_000);
}

public sealed class CancelOverdueChunkCommandValidator : AbstractValidator<CancelOverdueChunkCommand>
{
    public CancelOverdueChunkCommandValidator() => RuleFor(c => c.OrderIds.Count).InclusiveBetween(1, CancelOverdueOrdersHandler.ChunkSize);
}
