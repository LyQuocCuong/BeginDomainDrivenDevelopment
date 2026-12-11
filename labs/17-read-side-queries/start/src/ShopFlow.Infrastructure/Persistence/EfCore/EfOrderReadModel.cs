using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common;
using ShopFlow.Application.Ordering;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Infrastructure.Persistence.EfCore;

/// <summary>
/// Lab 17 — the read side on EF Core. Same database, different rules from the repositories:
///   • AsNoTracking: nothing will be changed, so no change-tracker snapshots (memory, CPU);
///   • projection (Select): only the columns the screen shows — the jsonb Lines column is never read for a list;
///   • the database filters, counts, sorts and pages: exactly TWO commands per page (COUNT + SELECT … LIMIT).
/// </summary>
public sealed class EfOrderReadModel(ShopFlowDbContext db) : IOrderReadModel
{
    public async Task<OrderDto?> GetByIdAsync(Guid orderId, CancellationToken ct = default)
    {
        // A detail screen shows the whole order, so reading the whole row is the right shape. Still untracked.
        var id = new OrderId(orderId);
        var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct);
        return order is null ? null : OrderDto.From(order);
    }

    public async Task<PagedResult<OrderSummaryDto>> ListAsync(Guid? customerId, OrderStatus? status, int page, int pageSize,
        CancellationToken ct = default)
    {
        // TODO Lab 17: one page of the back-office list, entirely in the database:
        //   1. start from db.Orders.AsNoTracking(); filter by customer (new CustomerId(…)) and status when given;
        //   2. total = CountAsync;
        //   3. OrderByDescending(o => o.Id), Skip/Take, then Select ONLY the columns the summary needs
        //      (never the jsonb Lines; price parts as (decimal?)o.Price!.Subtotal.Amount …) → ToListAsync;
        //   4. unwrap the value objects (r.Id.Value …) in memory and compute AmountDue = Subtotal - Discount + ShippingFee.
        // Exactly two SQL commands per page — a test counts them.
        await Task.CompletedTask;
        throw new NotImplementedException("TODO Lab 17");
    }
}
