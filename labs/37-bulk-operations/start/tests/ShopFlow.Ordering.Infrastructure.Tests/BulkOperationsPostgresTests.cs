using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Orders.Marketplace;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// Lab 37 — the bulk jobs against a REAL PostgreSQL. The number of SQL commands is asserted, never the time: a count is
/// the same on every machine. (BulkMeasurements prints the times.)
/// The database is shared with other tests, so every test works in its own far-away year.
/// </summary>
[Collection(PostgresCollection.Name)]
public class BulkOperationsPostgresTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ServiceProvider Services(DateTimeOffset now, params IInterceptor[] interceptors) => new ServiceCollection()
        .AddLogging().AddCatalogModule().AddInventoryModule().AddOrderingModule(postgres.ConnectionString)
        .AddWolverineOutboxOf(postgres)
        .ConfigureDbContext<OrderingDbContext>(options => options.AddInterceptors(interceptors))
        .AddSingleton<TimeProvider>(new FakeTimeProvider(now))
        .BuildServiceProvider();

    private static async Task<TResult> Send<TResult>(IServiceProvider services, ICommand<TResult> command)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(command, Ct);
    }

    private async Task<List<Order>> Stored(IEnumerable<Order> orders)
    {
        var list = orders.ToList();
        await using var db = postgres.NewDbContext();
        db.Orders.AddRange(list);
        await db.SaveChangesAsync(Ct);
        return list;
    }

    private Task<List<Order>> Overdue(int count, DateTimeOffset now) =>
        Stored(Enumerable.Range(0, count).Select(_ => OrderBuilder.AnOrder().PlacedAt(now.AddHours(-30)).Build()));

    private async Task<Dictionary<OrderId, OrderStatus>> Statuses(IEnumerable<Order> orders)
    {
        var ids = orders.Select(o => o.Id).ToList();
        await using var db = postgres.NewDbContext();
        return await db.Orders.AsNoTracking().Where(o => ids.Contains(o.Id)).ToDictionaryAsync(o => o.Id, o => o.Status, Ct);
    }

    // ---- level 1: chunks of aggregates -----------------------------------------------------------------------------

    [Fact]
    public async Task Cancelling_250_overdue_orders_loads_and_saves_per_chunk_not_per_order()
    {
        var now = new DateTimeOffset(1971, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var orders = await Overdue(250, now);
        var sql = new SqlRecorder();
        await using var services = Services(now, sql);

        var report = await Send(services, new CancelOverdueOrdersCommand(MaxOrders: 1_000));

        report.Cancelled.ShouldBe(orders.Select(o => o.Id.Value), ignoreOrder: true);
        (await Statuses(orders)).Values.ShouldAllBe(status => status == OrderStatus.Cancelled);
        // One by one it was 1 + 250 loads. Now: the candidates, then one load per chunk of 100.
        sql.Commands.Count(c => c.StartsWith("SELECT")).ShouldBe(1 + 3);
        sql.Commands.Count(c => c.Contains("UPDATE ordering.\"Orders\"")).ShouldBe(3);   // each carries a chunk of UPDATEs
    }

    /// <summary>The first time a chunk is saved, the customer's payment for one of its orders arrives just before.</summary>
    private sealed class PaymentArrivesFirst(PostgresFixture postgres, OrderId paid) : SaveChangesInterceptor
    {
        private int _done;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Exchange(ref _done, 1) == 0)
            {
                await using var other = postgres.NewDbContext();
                var order = await other.Orders.SingleAsync(o => o.Id == paid, cancellationToken);
                order.ConfirmPayment(order.AmountDue).ShouldSucceed();
                await other.SaveChangesAsync(cancellationToken);
            }
            return result;
        }
    }

    [Fact]
    public async Task An_order_paid_at_the_last_moment_is_kept_and_the_rest_of_its_chunk_is_still_cancelled()
    {
        var now = new DateTimeOffset(1972, 1, 10, 0, 0, 0, TimeSpan.Zero);
        await Send(Services(now), new CancelOverdueOrdersCommand(MaxOrders: 1_000));   // leftovers of the years before
        var orders = await Overdue(20, now);
        var paid = orders[7].Id;
        await using var services = Services(now, new PaymentArrivesFirst(postgres, paid));

        var report = await Send(services, new CancelOverdueOrdersCommand());

        report.Skipped.ShouldBe([paid.Value]);
        report.Cancelled.Count.ShouldBe(19);
        var statuses = await Statuses(orders);
        statuses[paid].ShouldBe(OrderStatus.Paid);
        statuses.Values.Count(s => s == OrderStatus.Cancelled).ShouldBe(19);
    }

    // ---- level 2: one statement ------------------------------------------------------------------------------------

    [Fact]
    public async Task Archiving_is_one_statement_and_the_database_decides_like_the_domain()
    {
        var now = new DateTimeOffset(1980, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var cutoff = now.AddYears(-ArchivableOrder.YearsKept);
        DateTimeOffset[] placed = [cutoff.AddDays(-400), cutoff.AddSeconds(-1), cutoff, cutoff.AddSeconds(1)];
        Func<OrderBuilder, OrderBuilder>[] statuses =
        [
            b => b, b => b.Paid(), b => b.Packed(), b => b.Shipped(), b => b.Delivered(),
            b => b.ReturnRequested(), b => b.Returned(), b => b.Refunded(),
        ];
        var orders = await Stored(
            from at in placed
            from inStatus in statuses
            select inStatus(OrderBuilder.AnOrder().PlacedAt(at)).Build());
        var cancelled = OrderBuilder.AnOrder().PlacedAt(placed[0]).Build();
        cancelled.Cancel(new Domain.Orders.Cancellation.CustomerCancellation(cancelled.CustomerId)).ShouldSucceed();
        orders.AddRange(await Stored([cancelled, OrderBuilder.AnOrder().Delivered().Build()]));   // the last one: no PlacedAt
        var sql = new SqlRecorder();
        await using var services = Services(now, sql);

        await Send(services, new ArchiveClosedOrdersCommand());

        sql.Commands.ShouldHaveSingleItem().ShouldStartWith("UPDATE ordering.\"Orders\"");
        await using var db = postgres.NewDbContext();
        var ids = orders.Select(o => o.Id).ToList();
        var inDatabase = await db.Orders.Where(o => ids.Contains(o.Id) && o.ArchivedAt != null).Select(o => o.Id).ToListAsync(Ct);
        var inDomain = orders.Where(o => o.Archive(now).IsSuccess).Select(o => o.Id);
        inDatabase.ShouldBe(inDomain, ignoreOrder: true);
        inDatabase.Count.ShouldBe(2 * 2 + 1);   // two ages × (delivered, refunded) + the cancelled one
    }

    [Fact]
    public async Task An_order_loaded_before_the_bulk_update_cannot_be_saved_over_it()
    {
        var now = new DateTimeOffset(1981, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var order = (await Stored([OrderBuilder.AnOrder().PlacedAt(now.AddYears(-3)).Delivered().Build()])).Single();
        await using var agent = postgres.NewDbContext();
        var loaded = await agent.Orders.SingleAsync(o => o.Id == order.Id, Ct);

        await using var services = Services(now);
        await Send(services, new ArchiveClosedOrdersCommand());

        loaded.ArchivedAt.ShouldBeNull();   // ExecuteUpdate does not touch objects that are already in memory…
        loaded.RequestReturn("Broken after three years").ShouldSucceed();
        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => agent.SaveChangesAsync(Ct));   // …but xmin has moved on
    }

    // ---- level 3: COPY into staging, then chunks -------------------------------------------------------------------

    private static MarketplaceOrderRow Row(string orderNo, string email = "buyer@example.com") =>
        new(orderNo, email, [new PlaceOrderLine("CASE-01", 1, 120_000m)]);

    private async Task<Guid> Account()
    {
        await using var db = postgres.NewDbContext();
        var account = CustomerMother.Unique("A Marketplace");
        db.Customers.Add(account);
        await db.SaveChangesAsync(Ct);
        return account.Id.Value;
    }

    [Fact]
    public async Task A_file_is_received_with_COPY_and_becomes_orders_chunk_by_chunk()
    {
        var sql = new SqlRecorder();
        await using var services = Services(DateTimeOffset.UtcNow, sql);
        var marketplace = $"m{Guid.NewGuid():N}"[..12];
        List<MarketplaceOrderRow> rows = [.. Enumerable.Range(1, 250).Select(i => Row($"NO-{i}")), Row("NO-251", "no e-mail"), Row("NO-1")];

        var import = (await Send(services, new ReceiveMarketplaceFileCommand(marketplace, await Account(), rows))).ShouldSucceed();
        sql.Commands.ShouldNotContain(c => c.Contains("INSERT INTO ordering.\"MarketplaceImportRows\""));   // no INSERT per row

        sql.Commands.Clear();
        var report = (await Send(services, new ProcessMarketplaceImportCommand(import))).ShouldSucceed();

        (report.Rows, report.Imported, report.Duplicates, report.Pending).ShouldBe((252, 250, 1, 0));
        report.Rejected.ShouldBe([new RejectedRow(251, "NO-251", "marketplace.invalid_email")]);
        sql.Commands.Count(c => c.Contains("INSERT INTO ordering.\"Orders\"")).ShouldBe(3);                 // one per chunk
        sql.Commands.Count.ShouldBeLessThan(30);

        var again = (await Send(services, new ProcessMarketplaceImportCommand(import))).ShouldSucceed();    // sent twice
        again.ShouldBeEquivalentTo(report);
        await using var db = postgres.NewDbContext();
        var first = new MarketplaceReference(marketplace, "NO-1");
        (await db.Orders.CountAsync(o => o.MarketplaceReference == first, Ct)).ShouldBe(1);
    }

    /// <summary>Between "do we have it?" and our commit, another import stores the same marketplace order.</summary>
    private sealed class OtherImportWins(PostgresFixture postgres, MarketplaceReference reference) : SaveChangesInterceptor
    {
        private int _done;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var savesOrders = eventData.Context!.ChangeTracker.Entries<Order>().Any(e => e.State == EntityState.Added);
            if (savesOrders && Interlocked.Exchange(ref _done, 1) == 0)
            {
                await using var other = postgres.NewDbContext();
                other.Orders.Add(Order.ImportFromMarketplace(reference, CustomerId.New(), new Email("buyer@example.com"),
                    [new OrderLine(new Sku("CASE-01"), new Quantity(1), Money.Vnd(120_000m))], DateTimeOffset.UtcNow).Value);
                await other.SaveChangesAsync(cancellationToken);
            }
            return result;
        }
    }

    [Fact]
    public async Task Two_imports_racing_for_one_order_store_it_once_and_lose_nothing_else()
    {
        var marketplace = $"m{Guid.NewGuid():N}"[..12];
        var contested = new MarketplaceReference(marketplace, "NO-3");
        await using var services = Services(DateTimeOffset.UtcNow, new OtherImportWins(postgres, contested));
        var import = (await Send(services, new ReceiveMarketplaceFileCommand(marketplace, await Account(),
            [.. Enumerable.Range(1, 10).Select(i => Row($"NO-{i}"))]))).ShouldSucceed();

        var report = (await Send(services, new ProcessMarketplaceImportCommand(import))).ShouldSucceed();

        (report.Imported, report.Duplicates, report.Pending).ShouldBe((9, 1, 0));   // the unique index had the last word
        await using var db = postgres.NewDbContext();
        (await db.Orders.CountAsync(o => o.MarketplaceReference == contested, Ct)).ShouldBe(1);
    }
}
