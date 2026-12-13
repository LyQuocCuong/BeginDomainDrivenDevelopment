using Microsoft.EntityFrameworkCore;
using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.Ordering;

namespace ShopFlow.Infrastructure.Persistence.EfCore;

/// <summary>
/// The Unit of Work: one instance per request (scoped), shared by every repository of that request, so one
/// SaveChangesAsync commits everything the use case touched in ONE database transaction.
/// The domain never sees this class — it only knows its own repository interfaces (persistence ignorance).
/// </summary>
public sealed class ShopFlowDbContext(DbContextOptions<ShopFlowDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Cart> Carts => Set<Cart>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShopFlowDbContext).Assembly);
}
