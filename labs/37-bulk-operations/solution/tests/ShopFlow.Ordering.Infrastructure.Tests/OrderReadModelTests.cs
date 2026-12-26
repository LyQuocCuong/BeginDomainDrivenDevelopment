using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// The read side against PostgreSQL. Each test seeds orders for its OWN new customer and filters by it, so tests
/// sharing the container never see each other's rows.
/// </summary>
[Collection(PostgresCollection.Name)]
public class OrderReadModelTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Stores <paramref name="count"/> placed orders (300.000 đ + 30.000 đ shipping each); the first <paramref name="paid"/> are paid.</summary>
    private async Task<(CustomerId Customer, List<OrderId> Ids)> Seed(int count, int paid = 0)
    {
        var customer = CustomerId.New();
        var ids = new List<OrderId>();
        await using var db = postgres.NewDbContext();
        for (var i = 0; i < count; i++)
        {
            var order = Order.StartCheckout(customer, new Email("an@example.com"));
            order.AddLine(new Sku("CASE-01"), new Quantity(2), Money.Vnd(150_000m));
            order.Place(new PricingService(), CustomerMother.Linh(MembershipTier.Regular), null, new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.FromHours(7)));
            if (i < paid) order.ConfirmPayment(order.AmountDue);
            await new EfOrderRepository(db).AddAsync(order);
            ids.Add(order.Id);
        }
        await db.SaveChangesAsync();
        return (customer, ids);
    }

    [Fact]
    public async Task The_overdue_job_finds_its_candidates_in_SQL_and_the_placement_time_round_trips()   // Lab 26
    {
        // Far in the past, so the rows other tests put in the shared database never fall inside this window.
        var cutoff = new DateTimeOffset(1999, 1, 2, 0, 0, 0, TimeSpan.Zero);
        Order Placed(DateTimeOffset at) => OrderBuilder.AnOrder().PlacedAt(at).Build();
        var overdue = Placed(cutoff.AddHours(-5));
        var fresh = Placed(cutoff.AddHours(5));
        var paid = OrderBuilder.AnOrder().PlacedAt(cutoff.AddHours(-9)).Paid().Build();
        await using (var db = postgres.NewDbContext())
        {
            foreach (var order in new[] { overdue, fresh, paid })
                await new EfOrderRepository(db).AddAsync(order, Ct);
            await db.SaveChangesAsync(Ct);
        }

        await using var reading = postgres.NewDbContext();
        var candidates = await new EfOrderReadModel(reading).AwaitingPaymentPlacedBeforeAsync(cutoff, 500, Ct);

        candidates.ShouldContain(overdue.Id.Value);
        candidates.ShouldNotContain(fresh.Id.Value);
        candidates.ShouldNotContain(paid.Id.Value);
        (await new EfOrderRepository(reading).GetAsync(overdue.Id, Ct))!.PlacedAt.ShouldBe(cutoff.AddHours(-5));
    }

    [Fact]
    public async Task Walking_the_pages_returns_every_order_exactly_once()
    {
        var (customer, ids) = await Seed(25);
        await using var db = postgres.NewDbContext();
        var reader = new EfOrderReadModel(db);

        var pages = new List<OrderSummaryDto>();
        for (var page = 1; page <= 3; page++)
        {
            var result = await reader.ListAsync(customer.Value, null, page, pageSize: 10, ct: Ct);
            result.TotalCount.ShouldBe(25);
            result.TotalPages.ShouldBe(3);
            pages.AddRange(result.Items);
        }

        // A stable sort (by id) is what paging needs: no order shown twice, none skipped.
        // (Guid v7 is ordered by MILLISECOND only — orders created in the same millisecond may come in any order,
        //  but always in the same order.)
        pages.Select(o => o.Id).ShouldBe(ids.Select(id => id.Value), ignoreOrder: true);
        pages[0].ShouldBe(new OrderSummaryDto(pages[0].Id, customer.Value, "an@example.com", "AwaitingPayment", 330_000m, "VND"));
    }

    [Fact]
    public async Task Newer_orders_come_first()
    {
        var (customer, ids) = await Seed(1);
        await Task.Delay(5, Ct);                                   // a later millisecond → a larger Guid v7
        var (_, later) = await SeedFor(customer);
        await using var db = postgres.NewDbContext();

        var page = await new EfOrderReadModel(db).ListAsync(customer.Value, null, 1, 10, Ct);

        page.Items.Select(o => o.Id).ShouldBe([later.Value, ids[0].Value]);
    }

    private async Task<(CustomerId, OrderId)> SeedFor(CustomerId customer)
    {
        await using var db = postgres.NewDbContext();
        var order = Order.StartCheckout(customer, new Email("an@example.com"));
        order.AddLine(new Sku("CASE-01"), new Quantity(1), Money.Vnd(150_000m));
        order.Place();
        await new EfOrderRepository(db).AddAsync(order);
        await db.SaveChangesAsync();
        return (customer, order.Id);
    }

    [Fact]
    public async Task The_list_can_be_filtered_by_status()
    {
        var (customer, _) = await Seed(5, paid: 2);
        await using var db = postgres.NewDbContext();

        var paid = await new EfOrderReadModel(db).ListAsync(customer.Value, OrderStatus.Paid, 1, 20, Ct);

        paid.TotalCount.ShouldBe(2);
        paid.Items.ShouldAllBe(o => o.Status == "Paid");
    }

    [Fact]
    public async Task A_page_costs_two_SQL_commands_whatever_its_size()
    {
        var (customer, _) = await Seed(20);
        var sql = new SqlRecorder();
        await using var db = postgres.NewDbContext(sql);

        await new EfOrderReadModel(db).ListAsync(customer.Value, null, 1, 20, Ct);

        sql.Commands.Count.ShouldBe(2, string.Join("\n---\n", sql.Commands));   // COUNT(*) + one SELECT … LIMIT — never 1 + N
    }

    [Fact]
    public async Task The_list_reads_only_the_columns_it_shows()
    {
        var (customer, _) = await Seed(3);
        var sql = new SqlRecorder();
        await using var db = postgres.NewDbContext(sql);

        await new EfOrderReadModel(db).ListAsync(customer.Value, null, 1, 20, Ct);

        sql.Commands.ShouldAllBe(command => !command.Contains("\"Lines\""));   // the jsonb lines stay in the database
    }

    [Fact]
    public async Task Reading_tracks_nothing()
    {
        var (customer, ids) = await Seed(3);
        await using var db = postgres.NewDbContext();
        var reader = new EfOrderReadModel(db);

        await reader.ListAsync(customer.Value, null, 1, 20, Ct);
        await reader.GetByIdAsync(ids[0].Value, Ct);

        db.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact]
    public async Task The_detail_view_has_the_lines_and_an_unknown_id_is_null()
    {
        var (_, ids) = await Seed(1);
        await using var db = postgres.NewDbContext();
        var reader = new EfOrderReadModel(db);

        var order = (await reader.GetByIdAsync(ids[0].Value, Ct)).ShouldNotBeNull();
        order.Lines.ShouldHaveSingleItem().ShouldBe(new OrderLineDto("CASE-01", 2, 150_000m));
        order.AmountDue.ShouldBe(330_000m);
        (await reader.GetByIdAsync(Guid.CreateVersion7(), Ct)).ShouldBeNull();
    }
}
