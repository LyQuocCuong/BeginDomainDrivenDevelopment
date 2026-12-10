using Microsoft.EntityFrameworkCore;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Infrastructure.Persistence.EfCore;

// One repository per AGGREGATE ROOT (never one for OrderLine): it loads and adds the WHOLE aggregate.
// No Update(), no Save: the scoped DbContext tracks every loaded aggregate, and EfUnitOfWork commits them all.

public sealed class EfOrderRepository(ShopFlowDbContext db) : IOrderRepository
{
    // TODO Lab 16: load the WHOLE aggregate by its id (price and lines are part of the Orders row — no Include needed).
    public Task<Order?> GetAsync(OrderId id, CancellationToken ct = default) =>
        throw new NotImplementedException("TODO Lab 16");

    // TODO Lab 16: COUNT in SQL (CountAsync), never load the orders to count them in memory.
    public Task<int> CountAwaitingPaymentAsync(CustomerId customerId, CancellationToken ct = default) =>
        throw new NotImplementedException("TODO Lab 16");

    public async Task AddAsync(Order order, CancellationToken ct = default) => await db.Orders.AddAsync(order, ct);
}

public sealed class EfCustomerRepository(ShopFlowDbContext db) : ICustomerRepository
{
    public Task<Customer?> GetAsync(CustomerId id, CancellationToken ct = default) =>
        db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddAsync(Customer customer, CancellationToken ct = default) => await db.Customers.AddAsync(customer, ct);
}

public sealed class EfCartRepository(ShopFlowDbContext db) : ICartRepository
{
    public Task<Cart?> GetForCustomerAsync(CustomerId customerId, CancellationToken ct = default) =>
        db.Carts.FirstOrDefaultAsync(c => c.CustomerId == customerId, ct);

    public async Task AddAsync(Cart cart, CancellationToken ct = default) => await db.Carts.AddAsync(cart, ct);
}
