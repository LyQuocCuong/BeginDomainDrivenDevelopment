using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Domain;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Infrastructure;

/// <summary>
/// Lab 27: the Inventory module's own DbContext — its own schema, its own migrations, its own history table. Same
/// PostgreSQL database as Ordering (one deployable, one server), but no table is shared and no DbContext maps a table
/// of another module (ModuleBoundaryTests). Moving Inventory to its own database later changes only this class.
/// </summary>
public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public const string Schema = "inventory";

    public DbSet<StockItem> StockItems => Set<StockItem>();

    /// <summary>Lab 28: integration events already handled — committed in the same transaction as the stock changes.</summary>
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", Schema));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new StockItemConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
    }
}

internal sealed class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> item)
    {
        item.ToTable("StockItems");
        item.HasKey(i => i.Id);
        item.Property(i => i.Id).HasConversion(id => id.Value, value => new StockItemId(value)).ValueGeneratedNever();
        item.Property(i => i.Sku).HasConversion(sku => sku.Value, value => new Sku(value)).HasMaxLength(20);
        item.HasIndex(i => i.Sku).IsUnique();
        item.Property(i => i.OnHand);

        // Reservations are values owned by the stock item → one jsonb column, loaded and saved with it (like Order.Lines).
        item.Ignore(i => i.Reservations);
        item.ComplexCollection<List<Reservation>, Reservation>("_reservations", reservation => reservation.ToJson("Reservations"));

        // Two orders reserving the last units at the same time: the second UPDATE finds another xmin → conflict (Lab 18).
        item.Property<uint>("Version").IsRowVersion();

        item.Ignore(i => i.Reserved);
        item.Ignore(i => i.Available);
        item.Ignore(i => i.DomainEvents);
    }
}
