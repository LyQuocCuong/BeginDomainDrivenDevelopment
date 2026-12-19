using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.Ordering.Infrastructure.Tests;

[Collection(PostgresCollection.Name)]
public class UnitOfWorkTests(PostgresFixture postgres)
{
    private sealed class RecordingDispatcher : IDomainEventDispatcher
    {
        public List<IDomainEvent> Dispatched { get; } = [];

        public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct = default)
        {
            Dispatched.AddRange(domainEvents);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Events_of_every_saved_aggregate_are_dispatched_after_the_commit()
    {
        var events = new RecordingDispatcher();
        await using var db = postgres.NewDbContext();
        var customer = CustomerMother.Unique("Do Mai");
        var order = Order.StartCheckout(customer.Id, customer.Email);
        order.AddLine(new Sku("CASE-01"), new Quantity(1), Money.Vnd(150_000m));
        order.Place();
        await new EfCustomerRepository(db).AddAsync(customer);
        await new EfOrderRepository(db).AddAsync(order);

        await postgres.UnitOfWork(db, events).SaveChangesAsync();

        events.Dispatched.Select(e => e.GetType()).ShouldBe([typeof(CustomerRegistered), typeof(OrderPlaced)], ignoreOrder: true);
        order.DomainEvents.ShouldBeEmpty();                              // pulled: a second commit dispatches nothing
        await postgres.UnitOfWork(db, events).SaveChangesAsync();
        events.Dispatched.Count.ShouldBe(2);
    }

    [Fact]
    public async Task When_the_commit_fails_nothing_is_dispatched_and_nothing_is_stored()
    {
        var events = new RecordingDispatcher();
        var email = CustomerMother.UniqueEmail();
        await using (var first = postgres.NewDbContext())
        {
            await new EfCustomerRepository(first).AddAsync(Customer.Register("First", email));
            await postgres.UnitOfWork(first, new RecordingDispatcher()).SaveChangesAsync();
        }

        await using var db = postgres.NewDbContext();
        var duplicate = Customer.Register("Second", email);              // violates the unique index on Email
        var order = Order.StartCheckout(duplicate.Id, email);
        order.AddLine(new Sku("CASE-01"), new Quantity(1), Money.Vnd(150_000m));
        order.Place();
        await new EfCustomerRepository(db).AddAsync(duplicate);
        await new EfOrderRepository(db).AddAsync(order);

        await Should.ThrowAsync<DbUpdateException>(() => postgres.UnitOfWork(db, events).SaveChangesAsync());

        events.Dispatched.ShouldBeEmpty();
        await using var check = postgres.NewDbContext();
        (await new EfOrderRepository(check).GetAsync(order.Id)).ShouldBeNull();   // one transaction: the order rolled back too
        // …and so did its outgoing message (Lab 29: Wolverine's outbox — see WolverineOutboxTests).
    }
}
