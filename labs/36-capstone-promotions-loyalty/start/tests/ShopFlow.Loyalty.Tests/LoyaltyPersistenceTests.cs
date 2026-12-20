using Microsoft.EntityFrameworkCore;
using ShopFlow.Loyalty.Domain;
using ShopFlow.Loyalty.Infrastructure;
using ShopFlow.SharedKernel;
using Testcontainers.PostgreSql;

namespace ShopFlow.Loyalty.Tests;

/// <summary>Lab 36 — Loyalty's own schema in a real PostgreSQL: the migration, the seed, the jsonb ledger, the version.</summary>
[Trait("Category", "Integration")]
public sealed class LoyaltyPersistenceTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var db = NewContext();
        await db.Database.MigrateAsync();
    }

    public ValueTask DisposeAsync() => _postgres.DisposeAsync();

    private LoyaltyDbContext NewContext() =>
        new((DbContextOptions<LoyaltyDbContext>)LoyaltyDbContext.Configure(new DbContextOptionsBuilder<LoyaltyDbContext>(), _postgres.GetConnectionString()).Options);

    [Fact]
    public async Task The_migration_creates_the_loyalty_schema_with_the_migrated_demo_members()
    {
        await using var db = NewContext();

        var linh = await db.Accounts.SingleAsync(a => a.Id == DemoMembers.Gold, cancellationToken: Ct);

        (linh.Tier, linh.Balance, linh.Entries.Count).ShouldBe((LoyaltyTier.Gold, 5_000, 0));
        (await db.Database.SqlQueryRaw<string>("""SELECT table_schema AS "Value" FROM information_schema.tables WHERE table_name = 'Accounts'""").ToListAsync(cancellationToken: Ct))
            .ShouldBe(["loyalty"]);
    }

    [Fact]
    public async Task An_account_and_its_ledger_come_back_as_they_were_saved()
    {
        var member = new MemberId(Guid.CreateVersion7());
        var order = Guid.CreateVersion7();
        await using (var db = NewContext())
        {
            var account = LoyaltyAccount.Open(member);
            account.Earn(order, Money.Vnd(12_000_000m), DateTimeOffset.UtcNow);
            account.Reverse(order, Guid.CreateVersion7(), Money.Vnd(2_000_000m), DateTimeOffset.UtcNow);
            db.Accounts.Add(account);
            await db.SaveChangesAsync(Ct);
        }

        await using var read = NewContext();
        var loaded = await read.Accounts.SingleAsync(a => a.Id == member, cancellationToken: Ct);

        (loaded.Tier, loaded.Balance).ShouldBe((LoyaltyTier.Silver, 1_000));
        loaded.Entries.Select(e => (e.Kind, e.Points)).ShouldBe([(EntryKind.Earned, 1_200), (EntryKind.Reversed, 200)]);
        loaded.Earn(order, Money.Vnd(12_000_000m), DateTimeOffset.UtcNow).ShouldBe(0);   // the ledger still knows this order
    }

    [Fact]
    public async Task Two_messages_changing_the_same_account_at_once_cannot_both_win()
    {
        await using var first = NewContext();
        await using var second = NewContext();
        var a = await first.Accounts.SingleAsync(x => x.Id == DemoMembers.Regular, cancellationToken: Ct);
        var b = await second.Accounts.SingleAsync(x => x.Id == DemoMembers.Regular, cancellationToken: Ct);

        a.Earn(Guid.CreateVersion7(), Money.Vnd(1_000_000m), DateTimeOffset.UtcNow);
        b.Earn(Guid.CreateVersion7(), Money.Vnd(2_000_000m), DateTimeOffset.UtcNow);
        await first.SaveChangesAsync(Ct);

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());   // Wolverine retries it on fresh data
    }
}
