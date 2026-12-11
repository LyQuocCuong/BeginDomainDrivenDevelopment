using ShopFlow.Application.Abstractions;
using ShopFlow.Application.Common;
using ShopFlow.Domain.Common;

namespace ShopFlow.Infrastructure.Persistence.EfCore;

/// <summary>
/// The Unit of Work of a request: ONE SaveChanges = ONE transaction for every aggregate the DbContext tracks, then the
/// domain events those aggregates recorded are dispatched — only after the commit succeeded (Lab 12's rule, now
/// enforced in one place instead of in every handler).
/// </summary>
public sealed class EfUnitOfWork(ShopFlowDbContext db, IDomainEventDispatcher events) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);

        // Pull BEFORE dispatching: a handler may change another aggregate and call SaveChangesAsync again (nested
        // unit of work); the events pulled here are then already gone and can never be dispatched twice.
        var raised = db.ChangeTracker.Entries<IHasDomainEvents>()
            .SelectMany(entry => entry.Entity.PullDomainEvents())
            .ToList();

        await events.DispatchAsync(raised, ct);
    }
}
