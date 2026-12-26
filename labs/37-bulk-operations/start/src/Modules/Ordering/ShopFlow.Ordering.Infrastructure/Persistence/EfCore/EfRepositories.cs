using Microsoft.EntityFrameworkCore;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

// One repository per AGGREGATE ROOT (never one for OrderLine): it loads and adds the WHOLE aggregate.
// No Update(), no Save: the scoped DbContext tracks every loaded aggregate, and EfUnitOfWork commits them all.

public sealed class EfOrderRepository(OrderingDbContext db) : IOrderRepository
{
    public Task<Order?> GetAsync(OrderId id, CancellationToken ct = default) =>
        db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);   // owned lines and price come with the root automatically

    // Lab 37: WHERE "Id" = ANY (@ids) — one round trip, whatever the number of ids. Tracked, like GetAsync.
    public async Task<IReadOnlyList<Order>> GetManyAsync(IReadOnlyCollection<OrderId> ids, CancellationToken ct = default)
    {
        // TODO Lab 37 (3): one query for all the ids (Where + Contains) instead of one per id.
        List<Order> found = [];
        foreach (var id in ids)
            if (await GetAsync(id, ct) is { } order) found.Add(order);
        return found;
    }

    public async Task<IReadOnlyList<MarketplaceReference>> AlreadyImportedAsync(IReadOnlyCollection<MarketplaceReference> references,
        CancellationToken ct = default) =>
        await db.Orders.Where(o => o.MarketplaceReference != null && references.Contains(o.MarketplaceReference))
            .Select(o => o.MarketplaceReference!).ToListAsync(ct);

    public Task<int> CountAwaitingPaymentAsync(CustomerId customerId, CancellationToken ct = default) =>
        db.Orders.CountAsync(o => o.CustomerId == customerId && o.Status == OrderStatus.AwaitingPayment, ct);

    public async Task AddAsync(Order order, CancellationToken ct = default) => await db.Orders.AddAsync(order, ct);
}

public sealed class EfCustomerRepository(OrderingDbContext db) : ICustomerRepository
{
    public Task<Customer?> GetAsync(CustomerId id, CancellationToken ct = default) =>
        db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddAsync(Customer customer, CancellationToken ct = default) => await db.Customers.AddAsync(customer, ct);
}

public sealed class EfCartRepository(OrderingDbContext db) : ICartRepository
{
    public Task<Cart?> GetForCustomerAsync(CustomerId customerId, CancellationToken ct = default) =>
        db.Carts.FirstOrDefaultAsync(c => c.CustomerId == customerId, ct);

    public async Task AddAsync(Cart cart, CancellationToken ct = default) => await db.Carts.AddAsync(cart, ct);
}
