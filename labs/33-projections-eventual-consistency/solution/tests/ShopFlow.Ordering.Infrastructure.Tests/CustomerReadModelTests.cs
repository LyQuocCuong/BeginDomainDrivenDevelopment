using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// Lab 23 — the SAME specifications that PricingService checks in memory, run by PostgreSQL. What can go wrong only
/// shows up here: an expression EF Core cannot translate (exception), or a Func that silently counts in memory
/// (right number, wrong SQL — the second assertion of each test).
/// </summary>
[Collection(PostgresCollection.Name)]
public class CustomerReadModelTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_promotion_audience_is_counted_by_the_database()
    {
        var batch = await SeedBatch();
        var recorder = new SqlRecorder();
        await using var db = postgres.NewDbContext(recorder);

        var count = await new EfCustomerReadModel(db).CountAsync(PromotionCatalog.WelcomeVip.Audience.And(batch), Ct);

        count.ShouldBe(3);   // Gold (returning), Platinum (first-time), Regular (first-time)
        var sql = recorder.Commands.ShouldHaveSingleItem();
        sql.ShouldContain("count(*)");
        sql.ShouldContain("WHERE");      // filtered in PostgreSQL, not in .NET
        sql.ShouldContain("\"PaidOrders\"");
        sql.ShouldContain("\"Tier\"");
    }

    [Fact]
    public async Task A_vip_member_is_gold_or_above_in_SQL_too()
    {
        var batch = await SeedBatch();
        await using var db = postgres.NewDbContext();

        (await new EfCustomerReadModel(db).CountAsync(new IsVipMember().And(batch), Ct)).ShouldBe(2);
        (await new EfCustomerReadModel(db).CountAsync(new IsVipMember().Not().And(batch), Ct)).ShouldBe(3);
    }

    /// <summary>Five customers with a unique name prefix; returns a spec that matches only them (the DB is shared).</summary>
    private async Task<Specification<Customer>> SeedBatch()
    {
        var prefix = $"spec-{Guid.NewGuid():N}";
        (MembershipTier Tier, int PaidOrders)[] customers =
            [(MembershipTier.Gold, 2), (MembershipTier.Platinum, 0), (MembershipTier.Regular, 0),
             (MembershipTier.Regular, 1), (MembershipTier.Silver, 3)];

        await using (var db = postgres.NewDbContext())
        {
            var repository = new EfCustomerRepository(db);
            foreach (var (tier, paidOrders) in customers)
            {
                var customer = CustomerMother.Unique($"{prefix} {tier}", tier);
                for (var i = 0; i < paidOrders; i++) customer.RecordPaidOrder(Money.Vnd(100_000m));
                await repository.AddAsync(customer);
            }
            await db.SaveChangesAsync();
        }

        return Specification<Customer>.Where("this test's customers", c => c.Name.StartsWith(prefix));
    }
}
