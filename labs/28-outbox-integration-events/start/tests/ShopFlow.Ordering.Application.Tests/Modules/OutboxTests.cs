using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Contracts;
using ShopFlow.Ordering.Infrastructure.Outbox;
using static ShopFlow.Ordering.Application.Tests.Modules.ModuleCommunicationTests;

namespace ShopFlow.Ordering.Application.Tests.Modules;

/// <summary>
/// Lab 28 — "the order was saved but the warehouse never heard of it". The unit of work writes the integration event to
/// Ordering's OUTBOX with the order; a relay publishes it later, retries it until every subscriber succeeded, and never
/// loses it. Delivery is at-least-once, so Inventory's handlers are IDEMPOTENT (inbox).
/// </summary>
public class OutboxTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static IReadOnlyList<OutboxMessage> Outbox(IServiceProvider services) =>
        services.GetRequiredService<InMemoryOrderingOutbox>().All;

    private static async Task Cancel(IServiceProvider services, Guid orderId, Guid customerId)
    {
        await using var scope = services.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<IDispatcher>()
            .SendAsync(new CancelOrderCommand(orderId, CustomerId: customerId), Ct)).ShouldSucceed();
    }

    [Fact]
    public async Task Placing_an_order_records_its_integration_event_in_the_outbox_instead_of_publishing_it()
    {
        var spy = new SpyOnOrderPlaced();
        await using var services = Compose(s => s.AddSingleton<IIntegrationEventHandler<OrderPlacedIntegrationEvent>>(spy));
        var customer = await CustomerWithCart(services, "CASE-01", 2);

        (await Checkout(services, customer)).ShouldSucceed();

        var message = Outbox(services).ShouldHaveSingleItem();
        message.Type.ShouldBe($"{typeof(OrderPlacedIntegrationEvent).FullName}, ShopFlow.Ordering.Contracts");
        message.ProcessedAt.ShouldBeNull();
        spy.Received.ShouldBeEmpty();                                   // nobody has heard of it yet
    }

    [Fact]
    public async Task The_relay_publishes_a_message_once_and_marks_it_processed()
    {
        var spy = new SpyOnOrderPlaced();
        await using var services = Compose(s => s.AddSingleton<IIntegrationEventHandler<OrderPlacedIntegrationEvent>>(spy));
        var customer = await CustomerWithCart(services, "CASE-01", 2);
        (await Checkout(services, customer)).ShouldSucceed();

        (await RelayOutbox(services)).ShouldBe(1);
        (await RelayOutbox(services)).ShouldBe(0);                      // nothing pending any more

        spy.Received.ShouldHaveSingleItem();
        Outbox(services).ShouldHaveSingleItem().ProcessedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task A_failing_subscriber_keeps_the_message_pending_and_the_next_poll_retries_it()
    {
        var analytics = new FlakySubscriber(failures: 1);
        await using var services = Compose(s => s.AddSingleton<IIntegrationEventHandler<OrderPlacedIntegrationEvent>>(analytics));
        var customer = await CustomerWithCart(services, "CASE-01", 3);
        (await Checkout(services, customer)).ShouldSucceed();           // the order is committed whatever happens next

        (await RelayOutbox(services)).ShouldBe(0);
        var message = Outbox(services).ShouldHaveSingleItem();
        message.ProcessedAt.ShouldBeNull();                              // NOT lost (Lab 27 only logged it)…
        message.Attempts.ShouldBe(1);
        message.LastError.ShouldNotBeNull().ShouldContain("analytics is down");
        (await Stock(services, "CASE-01")).Reserved.ShouldBe(3);        // …Inventory, the other subscriber, already ran

        (await RelayOutbox(services)).ShouldBe(1);                       // …and retried: delivered to BOTH subscribers again

        analytics.Handled.ShouldBe(1);
        (await Stock(services, "CASE-01")).Reserved.ShouldBe(3);        // Inventory saw it twice, handled it once
        services.GetRequiredService<InMemoryInbox>().Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_message_that_keeps_failing_is_parked_after_the_maximum_attempts()
    {
        await using var services = Compose(s =>
            s.AddSingleton<IIntegrationEventHandler<OrderPlacedIntegrationEvent>>(new FlakySubscriber(failures: int.MaxValue)));
        var customer = await CustomerWithCart(services, "CASE-01", 1);
        (await Checkout(services, customer)).ShouldSucceed();

        for (var poll = 0; poll < OutboxOptions.Default.MaxAttempts + 2; poll++)
            await RelayOutbox(services);

        var message = Outbox(services).ShouldHaveSingleItem();
        message.Attempts.ShouldBe(OutboxOptions.Default.MaxAttempts);   // no endless retry loop…
        message.ProcessedAt.ShouldBeNull();                              // …and not silently dropped: it waits for a human
    }

    [Fact]
    public async Task A_failed_message_holds_back_the_messages_after_it_so_subscribers_see_them_in_order()
    {
        await using var services = Compose(s =>
            s.AddSingleton<IIntegrationEventHandler<OrderPlacedIntegrationEvent>>(new FlakySubscriber(failures: 1)));
        var customer = await CustomerWithCart(services, "IP16-128", 3);
        var orderId = (await Checkout(services, customer)).ShouldSucceed();
        await Cancel(services, orderId, customer);                      // OrderPlaced, then OrderCancelled, both pending

        (await RelayOutbox(services)).ShouldBe(0);                       // OrderPlaced failed → OrderCancelled waits
        Outbox(services)[1].Attempts.ShouldBe(0);

        (await RelayOutbox(services)).ShouldBe(2);                       // in order: placed, then cancelled
        (await Stock(services, "IP16-128")).Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task OrderPlaced_delivered_again_after_the_cancellation_does_not_reserve_the_stock_again()
    {
        await using var services = Compose();
        var customer = await CustomerWithCart(services, "IP16-128", 3);
        var orderId = (await Checkout(services, customer)).ShouldSucceed();
        await RelayOutbox(services);
        await Cancel(services, orderId, customer);
        await RelayOutbox(services);
        (await Stock(services, "IP16-128")).Reserved.ShouldBe(0);

        // The relay crashed after publishing OrderPlaced but before saving "processed" → it publishes it AGAIN.
        var placed = Outbox(services)[0].ToIntegrationEvent().ShouldBeOfType<OrderPlacedIntegrationEvent>();
        await services.GetRequiredService<IIntegrationEventBus>().PublishAsync(placed, Ct);

        // Reserve() alone is idempotent per order — but the reservation was released, so it would hold the stock of a
        // CANCELLED order. The inbox remembers that this event was handled: nothing happens.
        (await Stock(services, "IP16-128")).Reserved.ShouldBe(0);
    }

    [Fact]
    public void Ordering_publishes_only_the_domain_events_other_modules_need()
    {
        var order = OrderBuilder.AnOrder().WithLine("CASE-01", 2).Paid().Build();   // raised OrderPlaced, then OrderPaid

        var messages = new OrderingIntegrationEvents().ToOutboxMessages(order.PullDomainEvents());

        // OrderPaid stays inside Ordering; OrderPlaced crosses the module boundary, in the PUBLIC shape of the contract.
        var placed = messages.ShouldHaveSingleItem().ToIntegrationEvent().ShouldBeOfType<OrderPlacedIntegrationEvent>();
        placed.OrderId.ShouldBe(order.Id.Value);
        placed.Items.ShouldBe([new OrderedItem("CASE-01", 2)]);
    }

    private sealed class FlakySubscriber(int failures) : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
    {
        private int _calls;

        public int Handled { get; private set; }

        public Task HandleAsync(OrderPlacedIntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            if (_calls++ < failures)
                throw new InvalidOperationException("analytics is down");
            Handled++;
            return Task.CompletedTask;
        }
    }
}
