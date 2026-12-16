using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Abstractions;
using ShopFlow.Ordering.Contracts;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure.Outbox;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// Lab 28 — the Transactional Outbox against a REAL PostgreSQL: the order and its outbox row are ONE transaction
/// (both or neither); the relay publishes from ordering."OutboxMessages"; Inventory records what it handled in
/// inventory."InboxMessages" in ITS transaction. Composed like the Bootstrapper, with a spy listening to Ordering.
/// </summary>
[Collection(PostgresCollection.Name)]
public class OutboxPersistenceTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Spy _spy = new();

    private ServiceProvider Services() => new ServiceCollection()
        .AddCatalogModule()
        .AddInventoryModule(postgres.ConnectionString)
        .AddOrderingModule(postgres.ConnectionString)
        .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero)))
        .AddSingleton<IIntegrationEventHandler<OrderPlacedIntegrationEvent>>(_spy)
        .BuildServiceProvider();

    private static Order PlacedOrderFor(Customer customer, int quantity = 2)
    {
        var order = Order.StartCheckout(customer.Id, customer.Email);
        order.AddLine(new Sku("APP-PRO2"), new Quantity(quantity), Money.Vnd(6_000_000m)).ShouldSucceed();
        order.Place().ShouldSucceed();
        return order;
    }

    /// <summary>A few ticks of the background relay (other tests of the collection may have left messages pending).</summary>
    private static async Task Relay(IServiceProvider services)
    {
        for (var tick = 0; tick < 10; tick++)
        {
            await using var scope = services.CreateAsyncScope();
            if (await scope.ServiceProvider.GetRequiredService<OutboxProcessor<IOrderingOutbox>>().ProcessPendingAsync(Ct) == 0)
                return;
        }
    }

    private async Task<List<OutboxMessage>> OutboxRowsOf(OrderId orderId)
    {
        await using var db = postgres.NewDbContext();
        return (await db.OutboxMessages.AsNoTracking().ToListAsync(Ct))
            .Where(m => m.Content.Contains(orderId.Value.ToString())).ToList();
    }

    [Fact]
    public async Task The_order_and_its_outbox_row_are_committed_together_and_published_afterwards()
    {
        await using var services = Services();
        var customer = CustomerMother.Unique("Outbox Ok");
        var order = PlacedOrderFor(customer);
        await using (var scope = services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ICustomerRepository>().AddAsync(customer, Ct);
            await scope.ServiceProvider.GetRequiredService<IOrderRepository>().AddAsync(order, Ct);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct);
        }

        (await OutboxRowsOf(order.Id)).ShouldHaveSingleItem().ProcessedAt.ShouldBeNull();   // recorded, not yet sent
        _spy.Received.ShouldNotContain(e => e.OrderId == order.Id.Value);

        await Relay(services);

        _spy.Received.ShouldContain(e => e.OrderId == order.Id.Value);
        (await OutboxRowsOf(order.Id)).ShouldHaveSingleItem().ProcessedAt.ShouldNotBeNull();
        await using var inventory = postgres.NewInventoryDbContext();
        (await inventory.InboxMessages.CountAsync(Ct)).ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task When_the_commit_fails_there_is_no_outbox_row_and_nobody_hears_of_the_order()
    {
        await using var services = Services();
        var email = CustomerMother.UniqueEmail();
        await using (var scope = services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ICustomerRepository>().AddAsync(Customer.Register("First", email), Ct);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct);
        }

        var duplicate = Customer.Register("Second", email);              // violates the unique index on Email…
        var order = PlacedOrderFor(duplicate);
        await using (var scope = services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ICustomerRepository>().AddAsync(duplicate, Ct);
            await scope.ServiceProvider.GetRequiredService<IOrderRepository>().AddAsync(order, Ct);
            await Should.ThrowAsync<DbUpdateException>(
                () => scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct));   // …so the commit fails
        }

        await Relay(services);

        (await OutboxRowsOf(order.Id)).ShouldBeEmpty();                  // rolled back with the order
        // No GHOST event: publishing before the commit would have told Inventory about an order that does not exist.
        _spy.Received.ShouldNotContain(e => e.OrderId == order.Id.Value);
    }

    [Fact]
    public async Task Inventory_handles_an_event_delivered_twice_only_once()
    {
        await using var services = Services();
        var placed = new OrderPlacedIntegrationEvent(
            Guid.CreateVersion7(), Guid.NewGuid(), Guid.NewGuid(), [new OrderedItem("APP-PRO2", 4)], DateTimeOffset.UtcNow);
        var bus = services.GetRequiredService<IIntegrationEventBus>();
        var before = await Reserved(services, "APP-PRO2");

        await bus.PublishAsync(placed, Ct);
        await bus.PublishAsync(placed, Ct);                              // at-least-once: the relay crashed and resent it

        await using var inventory = postgres.NewInventoryDbContext();
        (await inventory.InboxMessages.CountAsync(m => m.EventId == placed.EventId, Ct)).ShouldBe(1);
        (await Reserved(services, "APP-PRO2")).ShouldBe(before + 4);
    }

    private static async Task<int> Reserved(IServiceProvider services, string sku)
    {
        await using var scope = services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IInventoryModule>().GetStockLevelAsync(sku, Ct)).ShouldNotBeNull().Reserved;
    }

    private sealed class Spy : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
    {
        private readonly List<OrderPlacedIntegrationEvent> _received = [];

        public IReadOnlyList<OrderPlacedIntegrationEvent> Received
        {
            get { lock (_received) return [.. _received]; }
        }

        public Task HandleAsync(OrderPlacedIntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            lock (_received) _received.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }
}
