using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Contracts;
using ShopFlow.SharedKernel;
using Wolverine.Tracking;

namespace ShopFlow.Ordering.Application.Tests.Modules;

/// <summary>
/// Lab 29 — "the warehouse sometimes misses an order, sometimes deducts it twice". Wolverine now carries Ordering's
/// integration events: retries with cooldown, a dead-letter queue for poison messages, and at-least-once delivery —
/// so Inventory's handlers must stay IDEMPOTENT (inbox), whatever Wolverine's own inbox already filters.
/// </summary>
public class MessagingTests
{
    [Fact]
    public async Task The_same_event_delivered_twice_reserves_the_stock_once()
    {
        await using var shop = await ModularMonolith.StartAsync();
        var customer = await shop.CustomerWithCartAsync("IP16-128", 3);
        var (_, messages) = await shop.CheckoutAsync(customer);
        var placed = messages.Executed.SingleMessage<OrderPlacedIntegrationEvent>();

        // The ack of the first delivery was lost: RabbitMQ delivers it again, in a NEW envelope (Wolverine's own inbox
        // only drops a copy with the same envelope id). Same EventId → Inventory's inbox recognises it.
        var again = await shop.RedeliverAsync(placed);

        again.Executed.SingleMessage<OrderPlacedIntegrationEvent>().EventId.ShouldBe(placed.EventId);
        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(3);
        shop.Services.GetRequiredService<InMemoryInbox>().Count.ShouldBe(1);
    }

    [Fact]
    public async Task OrderPlaced_delivered_again_after_the_cancellation_does_not_reserve_the_stock_again()
    {
        await using var shop = await ModularMonolith.StartAsync();
        var customer = await shop.CustomerWithCartAsync("IP16-128", 3);
        var (placedOrder, messages) = await shop.CheckoutAsync(customer);
        var placed = messages.Executed.SingleMessage<OrderPlacedIntegrationEvent>();
        (await shop.CancelAsync(placedOrder.ShouldSucceed(), customer)).Result.ShouldSucceed();
        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(0);

        await shop.RedeliverAsync(placed);

        // Reserve() alone is idempotent per order — but the reservation was released, so it would hold the stock of a
        // CANCELLED order: 3 units nobody can buy. The inbox remembers that this event was handled: nothing happens.
        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task A_transient_failure_is_retried_and_the_stock_is_reserved()
    {
        var flaky = new FailingStock(failures: 1, () => new ConcurrencyConflictException("someone reserved IP16-128 meanwhile"));
        await using var shop = await ModularMonolith.StartAsync(flaky.Install);
        var customer = await shop.CustomerWithCartAsync("IP16-128", 3);

        var (_, messages) = await shop.CheckoutAsync(customer);

        messages.AllRecordsInOrder(MessageEventType.ExecutionStarted)
            .Count(r => r.Message is ReserveStock).ShouldBe(2);   // Lab 31: Inventory's COMMAND failed once, retried once
        messages.MovedToErrorQueue.RecordsInOrder().ShouldBeEmpty();
        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(3);
    }

    [Fact]
    public async Task A_message_that_keeps_failing_goes_to_the_dead_letter_queue_instead_of_retrying_forever()
    {
        var broken = new FailingStock(failures: int.MaxValue, () => new InvalidOperationException("stock database is down"));
        await using var shop = await ModularMonolith.StartAsync(broken.Install);
        var customer = await shop.CustomerWithCartAsync("IP16-128", 3);

        var (placed, messages) = await shop.CheckoutAsync(customer);

        placed.ShouldSucceed();                                               // the order is committed whatever happens next
        messages.AllRecordsInOrder(MessageEventType.ExecutionStarted)
            .Count(r => r.Message is ReserveStock).ShouldBe(4);   // 1 attempt + 3 retries (ShopFlowMessaging)
        messages.MovedToErrorQueue.SingleMessage<ReserveStock>()   // parked for a human — not lost
            .OrderId.ShouldBe(placed.ShouldSucceed());
        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(0);
    }

    [Fact]
    public void Ordering_publishes_only_the_domain_events_other_modules_need()
    {
        var order = OrderBuilder.AnOrder().WithLine("CASE-01", 2).Paid().Build();   // raised OrderPlaced, then OrderPaid

        var published = new OrderingIntegrationEvents().ToIntegrationEvents(order.PullDomainEvents());

        // Both cross the boundary in the PUBLIC shape of the contract. Lab 31: OrderPaid too — the fulfilment process
        // waits for it (through the outbox, like every integration event).
        published.Select(e => e.GetType()).ShouldBe([typeof(OrderPlacedIntegrationEvent), typeof(OrderPaidIntegrationEvent)]);
        var placed = published[0].ShouldBeOfType<OrderPlacedIntegrationEvent>();
        placed.OrderId.ShouldBe(order.Id.Value);
        placed.Items.ShouldBe([new OrderedItem("CASE-01", 2)]);
    }

    /// <summary>Inventory's stock repository, failing the first <c>failures</c> reads.</summary>
    private sealed class FailingStock(int failures, Func<Exception> error)
    {
        private int _calls;

        public void Install(IServiceCollection services) =>
            services.Replace(ServiceDescriptor.Scoped<IStockItemRepository>(sp =>
                new Failing(sp.GetRequiredService<EventSourcedStockItemRepository>(), NextCallFails)));

        private bool NextCallFails(out Exception exception)
        {
            exception = error();
            return Interlocked.Increment(ref _calls) <= failures;
        }

        private delegate bool FailurePlan(out Exception exception);

        private sealed class Failing(IStockItemRepository inner, FailurePlan fails) : IStockItemRepository
        {
            public Task<IReadOnlyList<StockItem>> FindManyAsync(IReadOnlyCollection<Sku> skus, CancellationToken ct = default) =>
                fails(out var exception) ? throw exception : inner.FindManyAsync(skus, ct);

            public Task<StockItem?> FindAsync(Sku sku, CancellationToken ct = default) => inner.FindAsync(sku, ct);

            public Task AddAsync(StockItem item, CancellationToken ct = default) => inner.AddAsync(item, ct);
        }
    }
}
