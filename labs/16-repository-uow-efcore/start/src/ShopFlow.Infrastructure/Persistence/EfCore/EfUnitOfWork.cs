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

        // TODO Lab 16: after the commit, collect the domain events of every aggregate the DbContext tracks
        //   (db.ChangeTracker.Entries<IHasDomainEvents>() → PullDomainEvents()), THEN dispatch them with `events`.
        //   Pull before dispatching — a handler may call SaveChangesAsync again (see InMemoryUnitOfWork for the idea).
        _ = events;
    }
}
