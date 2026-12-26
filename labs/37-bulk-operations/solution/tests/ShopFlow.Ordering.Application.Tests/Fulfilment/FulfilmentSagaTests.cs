using ShopFlow.Inventory.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Tests.Modules;
using ShopFlow.Ordering.Contracts;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure.Fulfilment;
using ShopFlow.Ordering.Infrastructure.Payments;
using ShopFlow.SharedKernel;
using Wolverine;
using Wolverine.Tracking;

namespace ShopFlow.Ordering.Application.Tests.Fulfilment;

/// <summary>
/// Lab 31 — the order's fulfilment SAGA, end to end in one process (real Wolverine, in-memory saga storage, local
/// queues). Each test is one path through <see cref="OrderFulfilment"/>: the happy one, and every compensation.
/// Time is a FakeTimeProvider; the payment deadline (a scheduled timeout) is delivered by hand, as the scheduler would.
/// </summary>
public class FulfilmentSagaTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<(ModularMonolith Shop, Guid OrderId, ITrackedSession Messages)> PlacedOrderAsync(
        string sku = "IP16-128", int quantity = 2)
    {
        var shop = await ModularMonolith.StartAsync();
        var customer = await shop.CustomerWithCartAsync(sku, quantity);
        var (placed, messages) = await shop.CheckoutAsync(customer);
        return (shop, placed.ShouldSucceed(), messages);
    }

    [Fact]
    public async Task Placing_an_order_starts_its_fulfilment_which_holds_the_stock_until_the_deadline_plus_grace()
    {
        var (shop, orderId, messages) = await PlacedOrderAsync();
        await using var _ = shop;

        var reserve = messages.Sent.SingleMessage<ReserveStock>();
        reserve.OrderId.ShouldBe(orderId);
        reserve.CommandId.ShouldBe(messages.Executed.SingleMessage<OrderPlacedIntegrationEvent>().EventId);   // same event → same command
        reserve.HoldUntil.ShouldBe(Clock(shop).GetUtcNow() + TimeSpan.FromHours(24) + OrderFulfilment.HoldGrace);
        messages.Executed.SingleMessage<ReservationMade>().OrderId.ShouldBe(orderId);
        messages.Scheduled.SingleMessage<PaymentDeadline>().Id.ShouldBe(orderId);   // the timeout is on its way
        (await Held(shop, "IP16-128", orderId)).HoldUntil.ShouldBe(reserve.HoldUntil);
    }

    [Fact]
    public async Task A_paid_order_gets_its_stock_confirmed_and_the_fulfilment_ends_ready_to_ship()
    {
        var (shop, orderId, _) = await PlacedOrderAsync();
        await using var _s = shop;

        var messages = await PayAsync(shop, orderId);

        messages.Executed.SingleMessage<ConfirmReservation>().OrderId.ShouldBe(orderId);
        messages.Executed.SingleMessage<ReservationConfirmed>();
        (await Held(shop, "IP16-128", orderId)).HoldUntil.ShouldBeNull();   // kept until shipped
        (await StatusOf(shop, orderId)).ShouldBe(OrderStatus.Paid);
    }

    [Fact]
    public async Task No_payment_by_the_deadline_cancels_the_order_and_releases_the_stock()
    {
        var (shop, orderId, _) = await PlacedOrderAsync();
        await using var _s = shop;
        Clock(shop).Advance(TimeSpan.FromHours(24));

        var messages = await DeadlineAsync(shop, orderId);

        (await StatusOf(shop, orderId)).ShouldBe(OrderStatus.Cancelled);
        messages.Sent.SingleMessage<ReleaseStock>().Reason.ShouldBe("Payment not received in time");
        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task After_the_deadline_the_last_units_can_be_sold_to_someone_else()
    {
        // The ticket: the last two PRO-1TB held by an order nobody pays. Without the release they stay locked.
        var (shop, unpaid, _) = await PlacedOrderAsync("IP16-PRO-1TB", 2);
        await using var _s = shop;
        Clock(shop).Advance(TimeSpan.FromHours(24));
        await DeadlineAsync(shop, unpaid);

        var nextCustomer = await shop.CustomerWithCartAsync("IP16-PRO-1TB", 2);
        var (next, _) = await shop.CheckoutAsync(nextCustomer);

        next.ShouldSucceed();
        (await shop.StockAsync("IP16-PRO-1TB")).Reserved.ShouldBe(2);   // held for the new order now
    }

    [Fact]
    public async Task The_deadline_of_a_paid_order_changes_nothing()
    {
        var (shop, orderId, _) = await PlacedOrderAsync();
        await using var _s = shop;
        await PayAsync(shop, orderId);
        Clock(shop).Advance(TimeSpan.FromHours(24));

        var messages = await DeadlineAsync(shop, orderId);   // the saga has ended: a timeout for it is dropped

        messages.Sent.MessagesOf<ReleaseStock>().ShouldBeEmpty();
        (await StatusOf(shop, orderId)).ShouldBe(OrderStatus.Paid);
        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(2);
    }

    [Fact]
    public async Task A_deadline_that_comes_too_early_is_refused_by_the_cancellation_policy()
    {
        var (shop, orderId, _) = await PlacedOrderAsync();
        await using var _s = shop;
        Clock(shop).Advance(TimeSpan.FromHours(23));   // e.g. a scheduler on another clock

        await DeadlineAsync(shop, orderId);

        (await StatusOf(shop, orderId)).ShouldBe(OrderStatus.AwaitingPayment);   // the domain has the last word
        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(2);
    }

    [Fact]
    public async Task Stock_sold_out_before_the_reservation_cancels_the_order()
    {
        await using var shop = await ModularMonolith.StartAsync();
        // An order Ordering placed while the last units were still there (its availability check passed)…
        var order = OrderBuilder.AnOrder().WithLine("IP16-PRO-1TB", 2).Placed().Build();
        await shop.Services.GetRequiredService<IOrderRepository>().AddAsync(order, Ct);
        // …and someone else's reservation got them first.
        await HoldForAnotherOrder(shop, "IP16-PRO-1TB", 2, DateTimeOffset.MaxValue);

        var messages = await shop.TrackAsync(() => Publish(shop, new OrderPlacedIntegrationEvent(
            Guid.NewGuid(), order.Id.Value, order.CustomerId.Value, [new OrderedItem("IP16-PRO-1TB", 2)], DateTimeOffset.UtcNow)));

        messages.Executed.SingleMessage<ReservationRefused>().Reason.ShouldContain("IP16-PRO-1TB");
        (await StatusOf(shop, order.Id.Value)).ShouldBe(OrderStatus.Cancelled);
        messages.Sent.MessagesOf<ReleaseStock>().ShouldBeEmpty();   // nothing was held: nothing to give back
    }

    [Fact]
    public async Task A_payment_after_the_hold_expired_and_the_stock_was_sold_is_refunded()
    {
        var (shop, orderId, _) = await PlacedOrderAsync("IP16-PRO-1TB", 2);
        await using var _s = shop;
        // The scheduler was down: the deadline never fired, the hold expired, and the units went to another order.
        Clock(shop).Advance(TimeSpan.FromHours(26));
        await HoldForAnotherOrder(shop, "IP16-PRO-1TB", 2, Clock(shop).GetUtcNow().AddHours(25));

        var messages = await PayAsync(shop, orderId);   // the customer finally pays

        messages.Executed.SingleMessage<ReservationLost>().OrderId.ShouldBe(orderId);
        (await StatusOf(shop, orderId)).ShouldBe(OrderStatus.Refunded);
        shop.Services.GetRequiredService<InMemoryPaymentGateway>().Refunds
            .ShouldHaveSingleItem().Reason.ShouldStartWith("Out of stock after payment");
    }

    [Fact]
    public async Task A_hold_that_arrives_after_the_fulfilment_ended_is_given_straight_back()
    {
        await using var shop = await ModularMonolith.StartAsync();
        var orphan = Guid.NewGuid();   // no saga for it (ended, or never existed)
        await shop.TrackAsync(() => Publish(shop,
            new ReserveStock(Guid.NewGuid(), orphan, [new StockLine("IP16-128", 2)], DateTimeOffset.MaxValue)));

        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(0);   // NotFound(ReservationMade) → ReleaseStock
    }

    [Fact]
    public async Task Cancelling_before_payment_releases_the_stock_and_ends_the_fulfilment()
    {
        var (shop, orderId, _) = await PlacedOrderAsync();
        await using var _s = shop;
        var customerId = (await shop.Services.GetRequiredService<IOrderRepository>().GetAsync(new OrderId(orderId), Ct))!.CustomerId.Value;

        var (cancelled, messages) = await shop.CancelAsync(orderId, customerId);

        cancelled.ShouldSucceed();
        messages.Sent.SingleMessage<ReleaseStock>().Reason.ShouldBe("Order cancelled");
        (await shop.StockAsync("IP16-128")).Reserved.ShouldBe(0);
        Clock(shop).Advance(TimeSpan.FromHours(24));
        (await DeadlineAsync(shop, orderId)).Sent.MessagesOf<ReleaseStock>().ShouldBeEmpty();   // the saga is gone
    }

    // ---- helpers ----

    private static FakeTimeProvider Clock(ModularMonolith shop) => (FakeTimeProvider)shop.Services.GetRequiredService<TimeProvider>();

    private static async Task Publish(ModularMonolith shop, object message)
    {
        await using var scope = shop.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IMessageBus>().PublishAsync(message);
    }

    /// <summary>
    /// What the scheduler does 24 h later. PUBLISHING a TimeoutMessage would schedule it again (its delay travels with
    /// it), so the test INVOKES it: handled now, in process, like a timeout that has come due.
    /// </summary>
    private static Task<ITrackedSession> DeadlineAsync(ModularMonolith shop, Guid orderId) =>
        shop.TrackAsync(async () =>
        {
            await using var scope = shop.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync(new PaymentDeadline(orderId), Ct);
        });

    private static Task<ITrackedSession> PayAsync(ModularMonolith shop, Guid orderId) =>
        shop.TrackAsync(async () =>
        {
            await using var scope = shop.Services.CreateAsyncScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();
            var order = (await dispatcher.QueryAsync(new GetOrderByIdQuery(orderId), Ct))!;
            (await dispatcher.SendAsync(new ConfirmPaymentCommand(orderId, order.AmountDue), Ct)).ShouldSucceed();
        });

    private static async Task<OrderStatus> StatusOf(ModularMonolith shop, Guid orderId) =>
        (await shop.Services.GetRequiredService<IOrderRepository>().GetAsync(new OrderId(orderId), Ct))!.Status;

    /// <summary>Another order's hold, made straight in Inventory (that order's own saga is not part of the test).</summary>
    private static async Task HoldForAnotherOrder(ModularMonolith shop, string sku, int quantity, DateTimeOffset holdUntil)
    {
        await using var scope = shop.Services.CreateAsyncScope();
        var item = await scope.ServiceProvider.GetRequiredService<IStockItemRepository>().FindAsync(new Sku(sku), Ct);
        item!.ReleaseExpired(Clock(shop).GetUtcNow());
        item.Reserve(Guid.NewGuid(), new Quantity(quantity), holdUntil).ShouldSucceed();
        // Lab 32: the stock is event-sourced — a change that is not APPENDED did not happen.
        await scope.ServiceProvider.GetRequiredService<IInventoryUnitOfWork>().SaveChangesAsync(Ct);
    }

    private static async Task<Reservation> Held(ModularMonolith shop, string sku, Guid orderId)
    {
        await using var scope = shop.Services.CreateAsyncScope();
        var item = await scope.ServiceProvider.GetRequiredService<IStockItemRepository>().FindAsync(new Sku(sku), Ct);
        return item!.Reservations.Single(r => r.OrderId == orderId);
    }
}
