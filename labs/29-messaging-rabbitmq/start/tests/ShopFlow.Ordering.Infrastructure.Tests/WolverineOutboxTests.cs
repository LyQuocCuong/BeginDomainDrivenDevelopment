using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Abstractions;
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
        builder.UseWolverine(opts => opts.UseShopFlowMessaging(settings).PublishOrderingEvents(settings).ConsumeOrderingEvents(settings));
        var host = builder.Build();
        await host.StartAsync(Ct);
        return host;
    }

    private static Task<ITrackedSession> Track(IHost host, Func<Task> act) =>
        host.TrackActivity(TimeSpan.FromSeconds(30)).DoNotAssertOnExceptionsDetected()
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(_ => act()));

    private static Order PlacedOrderFor(Customer customer, int quantity = 2)
    {
        var order = Order.StartCheckout(customer.Id, customer.Email);
        order.AddLine(new Sku("APP-PRO2"), new Quantity(quantity), Money.Vnd(6_000_000m)).ShouldSucceed();
        order.Place().ShouldSucceed();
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
        messages.Executed.SingleMessage<OrderPlacedIntegrationEvent>().OrderId.ShouldBe(order.Id.Value);
        (await Reserved(host, "APP-PRO2")).ShouldBe(before + 2);
        await using var inventory = postgres.NewInventoryDbContext();
        (await inventory.InboxMessages.CountAsync(Ct)).ShouldBeGreaterThan(0);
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
    public async Task Inventory_handles_an_event_delivered_twice_only_once()
    {
        using var host = await StartAsync();
        var placed = new OrderPlacedIntegrationEvent(
            Guid.CreateVersion7(), Guid.NewGuid(), Guid.NewGuid(), [new OrderedItem("APP-PRO2", 4)], DateTimeOffset.UtcNow);
        var before = await Reserved(host, "APP-PRO2");

        await host.TrackActivity().PublishMessageAndWaitAsync(placed);
        await host.TrackActivity().PublishMessageAndWaitAsync(placed);   // a redelivery: new envelope, same EventId

        await using var inventory = postgres.NewInventoryDbContext();
        (await inventory.InboxMessages.CountAsync(m => m.EventId == placed.EventId, Ct)).ShouldBe(1);
        (await Reserved(host, "APP-PRO2")).ShouldBe(before + 4);
    }
}
