using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Persistence;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Ordering.Infrastructure.Tests;

[Collection(PostgresCollection.Name)]
public class CustomerAndCartPersistenceTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_customer_survives_the_round_trip_with_tier_and_paid_orders()
    {
        var customer = CustomerMother.Unique("Le Binh", MembershipTier.Silver);
        customer.RecordPaidOrder();
        await using (var db = postgres.NewDbContext())
        {
            await new EfCustomerRepository(db).AddAsync(customer, Ct);
            await db.SaveChangesAsync(Ct);
        }

        await using var read = postgres.NewDbContext();
        var loaded = (await new EfCustomerRepository(read).GetAsync(customer.Id, Ct)).ShouldNotBeNull();
        loaded.Name.ShouldBe("Le Binh");
        loaded.Email.ShouldBe(customer.Email);
        loaded.Tier.ShouldBe(MembershipTier.Silver);
        loaded.PaidOrders.ShouldBe(1);   // Lab 36: the points live in the Loyalty context
    }

    [Fact]
    public async Task The_demo_customers_are_seeded_by_the_migration()
    {
        await using var db = postgres.NewDbContext();

        (await new EfCustomerRepository(db).GetAsync(DemoCustomers.Gold, Ct)).ShouldNotBeNull().Tier.ShouldBe(MembershipTier.Gold);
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
