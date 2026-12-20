using ShopFlow.Domain.Carts;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.SharedKernel;
using ShopFlow.Infrastructure.Persistence;
using ShopFlow.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Infrastructure.Tests;

[Collection(PostgresCollection.Name)]
public class CustomerAndCartPersistenceTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_customer_survives_the_round_trip_with_tier_and_points()
    {
        var customer = Customer.Register("Le Binh", new Email($"binh.{Guid.NewGuid():N}@example.com"), CustomerTier.Silver);
        customer.EarnPointsFor(Money.Vnd(1_250_000m));
        await using (var db = postgres.NewDbContext())
        {
            await new EfCustomerRepository(db).AddAsync(customer, Ct);
            await db.SaveChangesAsync(Ct);
        }

        await using var read = postgres.NewDbContext();
        var loaded = (await new EfCustomerRepository(read).GetAsync(customer.Id, Ct)).ShouldNotBeNull();
        loaded.Name.ShouldBe("Le Binh");
        loaded.Email.ShouldBe(customer.Email);
        loaded.Tier.ShouldBe(CustomerTier.Silver);
        loaded.LoyaltyPoints.ShouldBe(125);
    }

    [Fact]
    public async Task The_demo_customers_are_seeded_by_the_migration()
    {
        await using var db = postgres.NewDbContext();

        (await new EfCustomerRepository(db).GetAsync(DemoCustomers.Gold, Ct)).ShouldNotBeNull().Tier.ShouldBe(CustomerTier.Gold);
    }

    [Fact]
    public async Task A_cart_is_found_by_its_customer_with_its_items()
    {
        var owner = CustomerId.New();
        var cart = Cart.StartFor(owner);
        cart.AddItem(new Sku("IP16-128"), new Quantity(1));
        cart.AddItem(new Sku("CASE-01"), new Quantity(2));
        await using (var db = postgres.NewDbContext())
        {
            await new EfCartRepository(db).AddAsync(cart, Ct);
            await db.SaveChangesAsync(Ct);
        }

        await using var read = postgres.NewDbContext();
        var loaded = (await new EfCartRepository(read).GetForCustomerAsync(owner, Ct)).ShouldNotBeNull();
        loaded.Id.ShouldBe(cart.Id);
        loaded.Items.ShouldBe(cart.Items, ignoreOrder: true);
    }
}
