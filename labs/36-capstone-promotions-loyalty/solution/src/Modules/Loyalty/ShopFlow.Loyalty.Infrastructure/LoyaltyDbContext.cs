using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Loyalty.Domain;

namespace ShopFlow.Loyalty.Infrastructure;

/// <summary>
/// Lab 36 — the Loyalty context's own tables, in its own schema "loyalty", with its own migrations (history table in
/// the schema too, like every module born after Lab 27). Same PostgreSQL database as Ordering in the monolith — never
/// the same tables: Ordering cannot JOIN loyalty.accounts, it hears about tiers through an event.
/// </summary>
public sealed class LoyaltyDbContext(DbContextOptions<LoyaltyDbContext> options) : DbContext(options)
{
    public const string Schema = "loyalty";

    public DbSet<LoyaltyAccount> Accounts => Set<LoyaltyAccount>();

    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", Schema));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new LoyaltyAccountConfiguration());
    }
}

internal sealed class LoyaltyAccountConfiguration : IEntityTypeConfiguration<LoyaltyAccount>
{
    public void Configure(EntityTypeBuilder<LoyaltyAccount> account)
    {
        account.ToTable("Accounts");
        account.HasKey(a => a.Id);
        account.Property(a => a.Id).HasConversion(id => id.Value, value => new MemberId(value)).ValueGeneratedNever();
        account.Property(a => a.Tier).HasConversion(tier => tier.Name, name => LoyaltyTier.FromName(name)).HasMaxLength(20);
        account.Property(a => a.Balance);
        account.Ignore(a => a.PointsToNextTier);
        account.Ignore(a => a.DomainEvents);

        // The ledger is part of the aggregate (idempotency needs it) → one jsonb column, loaded and saved with the account.
        // It only grows: a member with 10 years of orders has a big row. Hot spot of the Event Storming — split by year
        // or event-source the account (Lab 32) when it hurts, not before.
        account.Ignore(a => a.Entries);
        account.ComplexCollection<List<PointsEntry>, PointsEntry>("_entries", entry =>
        {
            entry.ToJson("Entries");
            entry.Property(e => e.Kind).HasConversion<string>();
        });

        // Two events of the same member at once (paid + refunded): the second commit loses and Wolverine retries it.
        account.Property<uint>("Version").IsRowVersion();

        // Initial load (Lab 34): the demo members who existed before Loyalty, with the tier Ordering had given them, are
        // inserted by the InitialLoyalty migration (HasData cannot seed a complex collection).
    }
}

/// <summary>Ordering's demo customers (DemoCustomers) as members — the same ids, copied, never referenced.</summary>
public static class DemoMembers
{
    public static readonly MemberId Regular = new(Guid.Parse("0193f0aa-0000-7000-8000-000000000001"));
    public static readonly MemberId Gold = new(Guid.Parse("0193f0aa-0000-7000-8000-000000000002"));

    public static IEnumerable<LoyaltyAccount> All() =>
        [LoyaltyAccount.Migrate(Regular, LoyaltyTier.Regular, 0), LoyaltyAccount.Migrate(Gold, LoyaltyTier.Gold, LoyaltyTier.Gold.ReachedAt)];
}

internal sealed class DesignTimeLoyaltyDbContextFactory : IDesignTimeDbContextFactory<LoyaltyDbContext>
{
    public LoyaltyDbContext CreateDbContext(string[] args) =>
        new((DbContextOptions<LoyaltyDbContext>)LoyaltyDbContext.Configure(new DbContextOptionsBuilder<LoyaltyDbContext>(),
            "Host=localhost;Port=5433;Database=shopflow;Username=shopflow;Password=shopflow_dev").Options);
}
