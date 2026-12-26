using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

/// <summary>
/// Lab 17 — the read side on EF Core. Same database, different rules from the repositories:
///   • AsNoTracking: nothing will be changed, so no change-tracker snapshots (memory, CPU);
///   • projection (Select): only the columns the screen shows — the jsonb Lines column is never read for a list;
///   • the database filters, counts, sorts and pages: exactly TWO commands per page (COUNT + SELECT … LIMIT).
/// </summary>
public sealed class EfOrderReadModel(OrderingDbContext db) : IOrderReadModel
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
        var orders = db.Orders.AsNoTracking().Where(o => o.ArchivedAt == null);   // Lab 37: the archive is out of sight
        if (customerId is { } customer)
        {
            var id = new CustomerId(customer);
            orders = orders.Where(o => o.CustomerId == id);
        }
        if (status is { } wanted)
            orders = orders.Where(o => o.Status == wanted);

        var total = await orders.CountAsync(ct);

        var rows = await orders
            .OrderByDescending(o => o.Id)                       // Guid v7: newest first, and a stable order for paging
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new
            {
                o.Id, o.CustomerId, o.CustomerEmail, o.Status, o.Currency,
                Subtotal = (decimal?)o.Price!.Subtotal.Amount,
                Discount = (decimal?)o.Price!.Discount.Amount,
                ShippingFee = (decimal?)o.Price!.ShippingFee.Amount,
            })
            .ToListAsync(ct);

        // Value objects are unwrapped AFTER the query: EF cannot translate members of value-converted properties
        // (o.Id.Value) into SQL, but it can read the converted column and we unwrap it in memory.
        var items = rows.Select(r => new OrderSummaryDto(r.Id.Value, r.CustomerId.Value, r.CustomerEmail.Value, r.Status.ToString(),
                (r.Subtotal ?? 0m) - (r.Discount ?? 0m) + (r.ShippingFee ?? 0m), r.Currency.Code))
            .ToList();

        return new PagedResult<OrderSummaryDto>(items, page, pageSize, total);
    }

    /// <summary>Lab 26: the overdue job's candidates — one indexed range scan, ids only.</summary>
    public async Task<IReadOnlyList<Guid>> AwaitingPaymentPlacedBeforeAsync(DateTimeOffset placedBefore, int max,
        CancellationToken ct = default) =>
        (await db.Orders.AsNoTracking()
            .Where(o => o.Status == OrderStatus.AwaitingPayment && o.PlacedAt < placedBefore)
            .OrderBy(o => o.PlacedAt)
            .Take(max)
            .Select(o => o.Id)
            .ToListAsync(ct))
        .Select(id => id.Value).ToList();
}
