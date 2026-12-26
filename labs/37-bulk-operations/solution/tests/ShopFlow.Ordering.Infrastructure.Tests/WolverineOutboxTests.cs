using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Ordering.Infrastructure.Fulfilment;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Contracts;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure.Messaging;
using ShopFlow.SharedKernel;
using Wolverine;
using Wolverine.Tracking;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// Lab 29 — Wolverine's durable outbox and inbox against a REAL PostgreSQL. The order and its outgoing message are ONE
/// transaction (Wolverine's envelope tables live in the "wolverine" schema of the same database); the message is sent
/// only after the commit; Inventory still records what it handled in inventory."InboxMessages". No broker here: the
/// durable local queues stand in for RabbitMQ (the API tests use a real one).
/// </summary>
[Collection(PostgresCollection.Name)]
public class WolverineOutboxTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Wolverine waits 5 s by default for a tracked session; a cascade (ReserveStock → ReservationMade → the saga →
    // ReleaseStock) on a busy machine (the whole suite, containers included) can take longer. Lab 35: 30 s.
    private static readonly TimeSpan Tracking = TimeSpan.FromSeconds(30);

    private async Task<IHost> StartAsync()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Testing" });
        builder.Logging.ClearProviders();
        builder.Services
            .AddCatalogModule()
            .AddInventoryModule(postgres.ConnectionString)
            .AddOrderingModule(postgres.ConnectionString)
            .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero)));
        var settings = new MessagingSettings(postgres.ConnectionString);
        builder.UseWolverine(opts => opts.UseShopFlowMessaging(settings).PublishOrderingEvents(settings).RunOrderFulfilment(settings).ConsumeInventoryCommands(settings));
        var host = builder.Build();
        await host.StartAsync(Ct);
        return host;
    }

    private static Task<ITrackedSession> Track(IHost host, Func<Task> act) =>
        host.TrackActivity(TimeSpan.FromSeconds(30)).DoNotAssertOnExceptionsDetected()
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(_ => act()));

    private static Order PlacedOrderFor(Customer customer, int quantity = 2, DateTimeOffset? placedAt = null)
    {
        var order = Order.StartCheckout(customer.Id, customer.Email);
        order.AddLine(new Sku("APP-PRO2"), new Quantity(quantity), Money.Vnd(6_000_000m)).ShouldSucceed();
        order.Place(placedAt).ShouldSucceed();
        return order;
    }

    private static async Task Save(IHost host, params object[] aggregates)
    {
        await using var scope = host.Services.CreateAsyncScope();
        foreach (var aggregate in aggregates)
        {
            if (aggregate is Customer customer)
                await scope.ServiceProvider.GetRequiredService<ICustomerRepository>().AddAsync(customer, Ct);
            if (aggregate is Order order)
                await scope.ServiceProvider.GetRequiredService<IOrderRepository>().AddAsync(order, Ct);
        }
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct);
    }

    private static async Task<int> Reserved(IHost host, string sku)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IInventoryModule>().GetStockLevelAsync(sku, Ct)).ShouldNotBeNull().Reserved;
    }

    [Fact]
    public async Task Wolverine_keeps_its_envelopes_in_its_own_schema_of_the_same_database()
    {
        using var host = await StartAsync();

        await using var db = postgres.NewDbContext();
        var tables = await db.Database.SqlQuery<string>(
            $"SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'wolverine'").ToListAsync(Ct);

        tables.ShouldContain("wolverine_outgoing_envelopes");   // the OUTBOX: waiting to be sent
        tables.ShouldContain("wolverine_incoming_envelopes");   // the INBOX: received, (being) handled
        tables.ShouldContain("wolverine_dead_letters");         // poison messages, for a human
    }

    [Fact]
    public async Task The_order_is_committed_with_its_message_which_Inventory_then_handles()
    {
        using var host = await StartAsync();
        var customer = CustomerMother.Unique("Outbox Ok");
        var order = PlacedOrderFor(customer);
        var before = await Reserved(host, "APP-PRO2");

        var messages = await Track(host, () => Save(host, customer, order));

        messages.Sent.SingleMessage<OrderPlacedIntegrationEvent>().OrderId.ShouldBe(order.Id.Value);
        messages.Executed.SingleMessage<OrderPlacedIntegrationEvent>().OrderId.ShouldBe(order.Id.Value);   // by the saga
        messages.Executed.SingleMessage<ReserveStock>().OrderId.ShouldBe(order.Id.Value);                // by Inventory
        (await Reserved(host, "APP-PRO2")).ShouldBe(before + 2);
        (await InventoryInbox(_ => true)).ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task The_fulfilment_saga_keeps_its_state_as_json_in_PostgreSQL_until_it_ends()
    {
        // Lab 31: durable saga storage. A process waiting 24 hours for a payment must survive a restart: its state is a
        // row of wolverine."order_fulfilment" (JSON + version for optimistic concurrency), deleted by MarkCompleted().
        using var host = await StartAsync();
        var clock = (FakeTimeProvider)host.Services.GetRequiredService<TimeProvider>();
        var customer = CustomerMother.Unique("Saga Row");
        var order = PlacedOrderFor(customer, placedAt: clock.GetUtcNow());

        var messages = await Track(host, () => Save(host, customer, order));

        messages.Executed.SingleMessage<ReservationMade>().OrderId.ShouldBe(order.Id.Value);
        messages.Scheduled.SingleMessage<PaymentDeadline>().Id.ShouldBe(order.Id.Value);
        (await SagaState(order.Id.Value)).ShouldNotBeNull().ShouldContain("\"Step\": \"AwaitingPayment\"");

        clock.Advance(TimeSpan.FromHours(24));   // the deadline comes due (handled now rather than waiting a day)
        await Track(host, async () =>
        {
            await using var scope = host.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync(new PaymentDeadline(order.Id.Value), Ct);
        });

        (await SagaState(order.Id.Value)).ShouldBeNull();   // cancelled → final step → the row is gone
        await using var db = postgres.NewDbContext();
        (await db.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id, Ct)).Status.ShouldBe(OrderStatus.Cancelled);
    }

    /// <summary>Lab 32: Inventory's inbox records are Marten documents in its schema.</summary>
    private async Task<int> InventoryInbox(System.Linq.Expressions.Expression<Func<InventoryInboxRecord, bool>> where)
    {
        using var store = postgres.NewInventoryStore();
        await using var session = store.QuerySession();
        // Marten 9 is async only. Called by its full name: EF Core's CountAsync is in scope in this file too.
        return await Marten.QueryableExtensions.CountAsync(session.Query<InventoryInboxRecord>().Where(where), Ct);
    }

    private async Task<string?> SagaState(Guid orderId)
    {
        await using var db = postgres.NewDbContext();
        return (await db.Database.SqlQuery<string>(
            $"SELECT body::text AS \"Value\" FROM wolverine.order_fulfilment WHERE id::text = {orderId.ToString()}").ToListAsync(Ct)).SingleOrDefault();
    }

    [Fact]
    public async Task Orders_cancelled_in_bulk_still_give_their_stock_back()   // Lab 37
    {
        using var host = await StartAsync();
        var now = host.Services.GetRequiredService<TimeProvider>().GetUtcNow();
        var customer = CustomerMother.Unique("Bulk Cancel");
        var orders = Enumerable.Range(0, 5).Select(_ => PlacedOrderFor(customer, quantity: 1, placedAt: now.AddHours(-25))).ToArray();
        var before = await Reserved(host, "APP-PRO2");
        await Track(host, () => Save(host, [customer, .. orders]));
        (await Reserved(host, "APP-PRO2")).ShouldBe(before + 5);

        await Track(host, async () =>
        {
            await using var scope = host.Services.CreateAsyncScope();
            var chunk = new CancelOverdueChunkCommand([.. orders.Select(o => o.Id.Value)]);
            (await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(chunk, Ct)).ShouldSucceed().Cancelled.Count.ShouldBe(5);
        });

        // One transaction, but five facts: every order said "I am cancelled", and the saga released the stock of each.
        (await Reserved(host, "APP-PRO2")).ShouldBe(before);
    }

    [Fact]
    public async Task The_messages_of_a_chunk_travel_in_the_same_batch_as_its_orders()   // Lab 37
    {
        using var host = await StartAsync();
        var customer = CustomerMother.Unique("Bulk Batch");
        var now = host.Services.GetRequiredService<TimeProvider>().GetUtcNow();
        var orders = Enumerable.Range(0, 60).Select(_ => PlacedOrderFor(customer, quantity: 1, placedAt: now.AddHours(-25))).ToArray();
        await using (var db = postgres.NewDbContext())
        {
            db.AddRange(customer);
            db.AddRange([.. orders]);
            await db.SaveChangesAsync(Ct);   // stored without a word: this test is about the cancellation only
        }

        var commands = 0;
        await Track(host, async () => commands = await RoundTrips.CountAsync(() => host.Services.GetRequiredService<IIsolatedDispatcher>()
            .SendInOwnScopeAsync(new CancelOverdueChunkCommand([.. orders.Select(o => o.Id.Value)]), Ct)));

        // One SELECT and one batch (60 UPDATEs + 60 envelopes). Without MapWolverineEnvelopeStorage: one INSERT per message.
        commands.ShouldBeLessThan(10);
    }

    [Fact]
    public async Task When_the_commit_fails_no_message_is_ever_sent()
    {
        using var host = await StartAsync();
        var email = CustomerMother.UniqueEmail();
        await Save(host, Customer.Register("First", email));
        var duplicate = Customer.Register("Second", email);              // violates the unique index on Email…
        var order = PlacedOrderFor(duplicate);

        var messages = await Track(host, async () =>
            await Should.ThrowAsync<DbUpdateException>(() => Save(host, duplicate, order)));   // …so the commit fails

        // No GHOST event: the message was part of the rolled-back transaction, Inventory never hears of the order.
        messages.Sent.MessagesOf<OrderPlacedIntegrationEvent>().ShouldBeEmpty();
        await using var db = postgres.NewDbContext();
        (await db.Orders.AsNoTracking().AnyAsync(o => o.Id == order.Id, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Inventory_handles_a_command_delivered_twice_only_once()
    {
        // Lab 31: Inventory now answers COMMANDS; its inbox is keyed by the CommandId.
        using var host = await StartAsync();
        var reserve = new ReserveStock(
            Guid.CreateVersion7(), Guid.NewGuid(), [new StockLine("APP-PRO2", 4)], DateTimeOffset.UtcNow.AddHours(25));
        var before = await Reserved(host, "APP-PRO2");

        await host.TrackActivity(Tracking).PublishMessageAndWaitAsync(reserve);
        await host.TrackActivity(Tracking).PublishMessageAndWaitAsync(reserve);   // a redelivery: new envelope, same CommandId

        (await InventoryInbox(r => r.EventId == reserve.CommandId)).ShouldBe(1);
        // No fulfilment runs for this made-up order: the saga's NotFound(ReservationMade) gave the hold straight back.
        (await Reserved(host, "APP-PRO2")).ShouldBe(before);
    }
}
