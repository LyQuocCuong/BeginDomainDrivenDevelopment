using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Promotions;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// Save with one DbContext, load with ANOTHER: only then do we know the aggregate survives the round trip through
/// PostgreSQL (the first context would just hand back the object it already tracks).
/// </summary>
[Collection(PostgresCollection.Name)]
public class OrderPersistenceTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly DateOnly Today = new(2026, 12, 10);
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.FromHours(7));   // Lab 26: Place takes the shop's local time

    private static Order NewOrder(params (string Sku, int Quantity, decimal Price)[] lines)
    {
        var order = Order.StartCheckout(CustomerId.New(), new Email("linh@example.com"));
        foreach (var (sku, quantity, price) in lines)
            Must(order.AddLine(new Sku(sku), new Quantity(quantity), Money.Vnd(price)));
        return order;
    }

    private static void Must(Result result) => result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.Code : null);

    private async Task Save(Order order)
    {
        await using var db = postgres.NewDbContext();
        var orders = new EfOrderRepository(db);
        await orders.AddAsync(order);
        await db.SaveChangesAsync();
    }

    private async Task<Order> Load(OrderId id)
    {
        await using var db = postgres.NewDbContext();
        return (await new EfOrderRepository(db).GetAsync(id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task A_draft_order_with_its_lines_survives_the_round_trip()
    {
        var order = NewOrder(("IP16-128", 1, 25_000_000m), ("APP-PRO2", 2, 5_000_000m));

        await Save(order);
        var loaded = await Load(order.Id);

        loaded.ShouldNotBeSameAs(order);
        loaded.ShouldBe(order);                                     // entity equality: same id
        loaded.CustomerId.ShouldBe(order.CustomerId);
        loaded.CustomerEmail.ShouldBe(new Email("linh@example.com"));
        loaded.Currency.ShouldBe(Currency.Vnd);
        loaded.Status.ShouldBe(OrderStatus.Draft);
        loaded.Price.ShouldBeNull();                                // Price columns all NULL
        loaded.Lines.ShouldBe(order.Lines, ignoreOrder: true);      // OrderLine is a value object: compared by value
        loaded.TotalAmount.ShouldBe(Money.Vnd(35_000_000m));
    }

    [Theory]   // Lab 21: the new statuses are stored as text — the longest one must fit the column
    [InlineData(OrderStatus.ReturnRequested)]
    [InlineData(OrderStatus.Returned)]
    public async Task A_status_of_the_return_flow_survives_the_round_trip(OrderStatus status)
    {
        var builder = OrderBuilder.AnOrder();
        var order = (status == OrderStatus.Returned ? builder.Returned() : builder.ReturnRequested()).Build();

        await Save(order);
        var loaded = await Load(order.Id);

        loaded.Status.ShouldBe(status);
        loaded.PermittedTriggers.ShouldBe(OrderLifecycle.PermittedTriggers(status));
    }

    [Fact]
    public async Task A_placed_order_keeps_its_price_quote()
    {
        var order = NewOrder(("APP-PRO2", 1, 300_000m));
        Must(order.Place(new PricingService(), CustomerMother.Linh(MembershipTier.Regular), null, Now));

        await Save(order);
        var loaded = await Load(order.Id);

        loaded.Status.ShouldBe(OrderStatus.AwaitingPayment);
        loaded.Price.ShouldNotBeNull().ShippingFee.ShouldBe(Money.Vnd(30_000m));
        loaded.AmountDue.ShouldBe(Money.Vnd(330_000m));
    }

    [Fact]
    public async Task A_fully_stacked_discount_reason_fits_in_its_column()   // Lab 24
    {
        var order = NewOrder(("APP-PRO2", 1, 2_000_000m));
        var platinum = CustomerMother.Linh(MembershipTier.Platinum);
        Coupon[] coupons =
        [
            new(new string('P', 30), 50m, Money.Vnd(0m), new DateOnly(2027, 12, 31)),       // the longest code allowed
            Coupon.AmountOffCoupon(new string('A', 30), Money.Vnd(100_000m), Money.Vnd(0m), new DateOnly(2027, 12, 31)),
        ];
        Must(order.Place(new PricingService(), platinum, coupons, Now, promotions: PromotionCatalog.Running));

        await Save(order);   // varchar(100) → PostgreSQL 22001 "value too long for type character varying(100)"
        var loaded = await Load(order.Id);

        loaded.Price.ShouldNotBeNull().DiscountReason!.Length.ShouldBeGreaterThan(100);
        loaded.Price.DiscountReason.ShouldEndWith("capped at 50%");
    }

    [Fact]
    public async Task Changes_made_through_the_aggregate_are_saved_by_the_unit_of_work()
    {
        var order = NewOrder(("IP16-128", 1, 25_000_000m), ("CASE-01", 1, 150_000m));
        await Save(order);

        await using (var db = postgres.NewDbContext())
        {
            var orders = new EfOrderRepository(db);
            var tracked = (await orders.GetAsync(order.Id, Ct))!;
            Must(tracked.ChangeQuantity(new Sku("IP16-128"), new Quantity(3)));   // replaces an immutable line
            Must(tracked.RemoveLine(new Sku("CASE-01")));
            await db.SaveChangesAsync(Ct);                                          // no Update(), no SQL: change tracking
        }

        var loaded = await Load(order.Id);
        loaded.Lines.ShouldHaveSingleItem().Quantity.ShouldBe(new Quantity(3));
        (await CountLinesInJson(order.Id)).ShouldBe(1);
    }

    [Fact]
    public async Task Counting_orders_awaiting_payment_is_translated_to_SQL()
    {
        var customer = CustomerId.New();
        for (var i = 0; i < 2; i++)
        {
            var order = Order.StartCheckout(customer, new Email("an@example.com"));
            Must(order.AddLine(new Sku("CASE-01"), new Quantity(1), Money.Vnd(150_000m)));
            Must(order.Place());
            await Save(order);
        }

        await using var db = postgres.NewDbContext();
        (await new EfOrderRepository(db).CountAwaitingPaymentAsync(customer, Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task Domain_events_are_not_stored_and_a_loaded_order_has_none()
    {
        var order = NewOrder(("CASE-01", 1, 150_000m));
        Must(order.Place());
        order.DomainEvents.ShouldNotBeEmpty();

        await Save(order);

        (await Load(order.Id)).DomainEvents.ShouldBeEmpty();
    }

    private async Task<int> CountLinesInJson(OrderId id)
    {
        await using var db = postgres.NewDbContext();
        return await db.Database.SqlQuery<int>($"""SELECT jsonb_array_length("Lines") AS "Value" FROM ordering."Orders" WHERE "Id" = {id.Value}""").SingleAsync();
    }
}
