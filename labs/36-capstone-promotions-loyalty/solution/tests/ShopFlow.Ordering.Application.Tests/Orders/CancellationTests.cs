using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Domain.Orders.Cancellation;
using ShopFlow.Ordering.Infrastructure;

namespace ShopFlow.Ordering.Application.Tests.Orders;

/// <summary>Lab 26: every entry point — the customer, support, the overdue job — goes through the same domain rule.</summary>
public class CancellationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider _clock = new(Now);
    private readonly ServiceProvider _services;

    public CancellationTests() => _services = new ServiceCollection().AddOrderingApplication().AddOrderingInfrastructure().AddCatalogModule().AddInventoryModule()
        .AddSingleton<TimeProvider>(_clock).BuildServiceProvider();

    private IDispatcher Dispatcher => _services.GetRequiredService<IDispatcher>();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Order> Stored(Order order)
    {
        await _services.GetRequiredService<IOrderRepository>().AddAsync(order, Ct);
        return order;
    }

    [Fact]
    public async Task A_customer_cannot_cancel_someone_elses_order_whatever_the_entry_point()
    {
        var order = await Stored(OrderBuilder.AnOrder().Placed().Build());

        // No endpoint in between: a mobile app, a chatbot or a test can send this command — the rule still holds.
        (await Dispatcher.SendAsync(new CancelOrderCommand(order.Id.Value, CustomerId: Guid.NewGuid()), Ct))
            .ShouldFailWith(OrderErrors.NotFound);
        order.Status.ShouldBe(OrderStatus.AwaitingPayment);
    }

    [Fact]
    public async Task The_owner_cancels_her_order()
    {
        var order = await Stored(OrderBuilder.AnOrder().Placed().Build());

        (await Dispatcher.SendAsync(new CancelOrderCommand(order.Id.Value, CustomerId: order.CustomerId.Value), Ct)).ShouldSucceed();

        order.Status.ShouldBe(OrderStatus.Cancelled);
    }

    [Theory]
    [InlineData(false, false)]   // nobody
    [InlineData(true, true)]     // both at once
    public async Task A_cancellation_says_who_asks_exactly_once(bool customer, bool agent)
    {
        var command = new CancelOrderCommand(Guid.NewGuid(), customer ? Guid.NewGuid() : null, agent ? "agent-07" : null, "x");

        (await Dispatcher.SendAsync(command, Ct)).ShouldFailWith("validation.failed");
    }

    [Fact]
    public async Task The_overdue_job_cancels_only_orders_whose_payment_window_has_passed()
    {
        var overdue = await Stored(OrderBuilder.AnOrder().PlacedAt(Now.AddHours(-25)).Build());
        var fresh = await Stored(OrderBuilder.AnOrder().PlacedAt(Now.AddHours(-2)).Build());
        var paid = await Stored(OrderBuilder.AnOrder().PlacedAt(Now.AddHours(-30)).Paid().Build());
        var legacy = await Stored(OrderBuilder.AnOrder().Placed().Build());   // placed before Lab 26: no time known

        var report = await Dispatcher.SendAsync(new CancelOverdueOrdersCommand(), Ct);

        report.Cancelled.ShouldBe([overdue.Id.Value]);
        overdue.Status.ShouldBe(OrderStatus.Cancelled);
        new[] { fresh.Status, paid.Status, legacy.Status }
            .ShouldBe([OrderStatus.AwaitingPayment, OrderStatus.Paid, OrderStatus.AwaitingPayment]);
    }

    [Fact]
    public async Task The_policy_has_the_last_word_even_when_the_query_returns_too_much()
    {
        var orders = new ShopFlow.Ordering.Infrastructure.Persistence.InMemoryOrderRepository();
        var fresh = OrderBuilder.AnOrder().PlacedAt(Now.AddHours(-2)).Build();
        await orders.AddAsync(fresh, Ct);
        var handler = new CancelOverdueOrdersHandler(new EverythingReadModel([fresh.Id.Value]), orders,
            new ShopFlow.Ordering.Infrastructure.Persistence.InMemoryUnitOfWork(orders, new(), new(), new(), new RecordingDispatcher(), new(), new()), _clock);

        var report = await handler.HandleAsync(new CancelOverdueOrdersCommand(), Ct);

        report.Skipped.ShouldBe([fresh.Id.Value]);
        fresh.Status.ShouldBe(OrderStatus.AwaitingPayment);
    }

    [Fact]
    public async Task An_order_cancelled_by_the_job_tells_the_customer_why()
    {
        var orders = new ShopFlow.Ordering.Infrastructure.Persistence.InMemoryOrderRepository();
        var overdue = OrderBuilder.AnOrder().PlacedAt(Now.AddDays(-2)).Build();
        overdue.PullDomainEvents();
        await orders.AddAsync(overdue, Ct);
        var events = new RecordingDispatcher();
        var handler = new CancelOverdueOrdersHandler(new ShopFlow.Ordering.Infrastructure.Persistence.InMemoryOrderReadModel(orders), orders,
            new ShopFlow.Ordering.Infrastructure.Persistence.InMemoryUnitOfWork(orders, new(), new(), new(), events, new(), new()), _clock);

        await handler.HandleAsync(new CancelOverdueOrdersCommand(), Ct);

        var cancelled = events.Dispatched.ShouldHaveSingleItem().ShouldBeOfType<OrderCancelled>();
        cancelled.CancelledBy.ShouldBe(CancelledBy.System);
        cancelled.Reason.ShouldBe("Payment not received within 24 hours");
    }

    /// <summary>A read model whose filter is "wrong" — it returns every id it is given, overdue or not.</summary>
    private sealed class EverythingReadModel(IReadOnlyList<Guid> ids) : IOrderReadModel
    {
        public Task<OrderDto?> GetByIdAsync(Guid orderId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<PagedResult<OrderSummaryDto>> ListAsync(Guid? customerId, OrderStatus? status, int page, int pageSize,
            CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<Guid>> AwaitingPaymentPlacedBeforeAsync(DateTimeOffset placedBefore, int max,
            CancellationToken ct = default) => Task.FromResult(ids);
    }
}
