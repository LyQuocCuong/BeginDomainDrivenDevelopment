using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

/// <summary>
/// The Unit of Work: one instance per request (scoped), shared by every repository of that request, so one
/// SaveChangesAsync commits everything the use case touched in ONE database transaction.
/// The domain never sees this class — it only knows its own repository interfaces (persistence ignorance).
/// </summary>
public sealed class OrderingDbContext(DbContextOptions<OrderingDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Cart> Carts => Set<Cart>();

    /// <summary>Lab 28: integration events waiting to be published — part of the same transaction as the aggregates.</summary>
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    /// <summary>Lab 27: every table of the Ordering module lives in ITS OWN schema. No other module maps these tables.</summary>
    public const string Schema = "ordering";

    /// <summary>
    /// The one place that configures this DbContext (API, design time, tests). The migrations history table stays where
    /// Labs 16–26 created it (public."__EFMigrationsHistory"): existing databases recorded Ordering's migrations there,
    /// and EF reads that table BEFORE migrating — moving it would make EF re-run InitialCreate on tables that exist.
    /// A module born in Lab 27 (Inventory) starts with its history table inside its own schema.
    /// </summary>
    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderingDbContext).Assembly);
    }
}
