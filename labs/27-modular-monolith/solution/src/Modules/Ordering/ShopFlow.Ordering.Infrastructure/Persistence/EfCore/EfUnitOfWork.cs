using ShopFlow.Ordering.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

/// <summary>
/// The Unit of Work of a request: ONE SaveChanges = ONE transaction for every aggregate the DbContext tracks, then the
/// domain events those aggregates recorded are dispatched — only after the commit succeeded (Lab 12's rule, now
/// enforced in one place instead of in every handler).
/// </summary>
public sealed class EfUnitOfWork(OrderingDbContext db, IDomainEventDispatcher events) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException conflict)
        {
            // Lab 18: someone else committed this aggregate after we loaded it. Nothing was written (one transaction),
            // and no event will be dispatched. Translate to Application's own exception — Application knows no EF.
            throw new ConcurrencyConflictException(
                $"{conflict.Entries.Count} aggregate(s) were changed by another request since they were loaded.", conflict);
        }

        // Pull BEFORE dispatching: a handler may change another aggregate and call SaveChangesAsync again (nested
        // unit of work); the events pulled here are then already gone and can never be dispatched twice.
        var raised = db.ChangeTracker.Entries<IHasDomainEvents>()
            .SelectMany(entry => entry.Entity.PullDomainEvents())
            .ToList();

        await events.DispatchAsync(raised, ct);
    }
}
