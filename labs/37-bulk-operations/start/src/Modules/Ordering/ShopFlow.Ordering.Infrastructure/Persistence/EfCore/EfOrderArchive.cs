using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

/// <summary>
/// Lab 37 — one statement, however many orders: <c>UPDATE ordering."Orders" SET "ArchivedAt" = @at WHERE [the
/// specification]</c>. It runs at once, in its own transaction, past the change tracker and past the unit of work. EF does
/// not check xmin for it, and it need not: the WHERE is the check — PostgreSQL evaluates it again on a row that someone
/// else changed in the meantime. The update gives each row a new xmin, so an aggregate loaded BEFORE it can no longer be
/// saved over it.
/// </summary>
public sealed class EfOrderArchive(OrderingDbContext db) : IOrderArchive
{
    public async Task<int> ArchiveAsync(Specification<Order> which, DateTimeOffset at, CancellationToken ct = default)
    {
        // TODO Lab 37 (7): one ExecuteUpdateAsync over Where(which.ToExpression()). This version loads every order into
        //   memory to write ONE column of each — on a million rows it does not finish.
        var orders = await db.Orders.Where(which.ToExpression()).ToListAsync(ct);
        foreach (var order in orders)
            order.Archive(at);
        await db.SaveChangesAsync(ct);
        return orders.Count;
    }
}
