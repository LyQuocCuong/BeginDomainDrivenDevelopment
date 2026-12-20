using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Tests.TestSupport;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure;

namespace ShopFlow.Ordering.Application.Tests;

/// <summary>The use cases as the API sees them: commands and queries through IDispatcher, wired by AddOrderingApplication().</summary>
public class DispatcherTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ServiceProvider _services = new ServiceCollection()
        .AddOrderingApplication()
        .AddOrderingInfrastructure().AddCatalogModule().AddInventoryModule()
        .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)))
        .BuildServiceProvider();

    private IDispatcher Dispatcher => _services.GetRequiredService<IDispatcher>();

    private static CancelOrderCommand BySupport(Guid orderId) =>
        new(orderId, AgentId: "agent-07", Reason: "The customer called to cancel");   // Lab 26: who cancels, and why

    private async Task<Guid> Registered()
    {
        var customer = CustomerMother.Linh();
        await _services.GetRequiredService<ICustomerRepository>().AddAsync(customer);
        return customer.Id.Value;
    }

    private async Task<Guid> PlacedOrder() =>
        (await Dispatcher.SendAsync(new PlaceOrderCommand(await Registered(), [new PlaceOrderLine("APP-PRO2", 1, 5_000_000m)])))
        .ShouldSucceed();

    [Fact]
    public async Task A_command_and_a_query_find_their_handlers_through_the_dispatcher()
    {
        var id = await PlacedOrder();

        var order = await Dispatcher.QueryAsync(new GetOrderByIdQuery(id), Ct);

        order.ShouldNotBeNull().Status.ShouldBe("AwaitingPayment");
    }

    [Fact]
    public async Task Cancelling_an_order_awaiting_payment()
    {
        var id = await PlacedOrder();

        (await Dispatcher.SendAsync(BySupport(id), Ct)).ShouldSucceed();

        (await Dispatcher.QueryAsync(new GetOrderByIdQuery(id), Ct))!.Status.ShouldBe("Cancelled");
    }

    [Fact]
    public async Task A_paid_order_cannot_be_cancelled()
    {
        var id = await PlacedOrder();
        (await Dispatcher.SendAsync(new ConfirmPaymentCommand(id, 4_500_000m), Ct)).ShouldSucceed();   // first-time buyer: WELCOME-VIP 10%

        (await Dispatcher.SendAsync(BySupport(id), Ct)).ShouldFailWith(OrderErrors.AlreadyPaid);
    }

    [Fact]
    public async Task Cancelling_an_unknown_order_is_not_found() =>
        (await Dispatcher.SendAsync(BySupport(Guid.CreateVersion7()), Ct)).ShouldFailWith(OrderErrors.NotFound);

    [Fact]
    public async Task Cancelling_dispatches_OrderCancelled_after_the_save()
    {
        var orders = new ShopFlow.Ordering.Infrastructure.Persistence.InMemoryOrderRepository();
        var order = Order.StartCheckout(CustomerId.New(), new Email("an@example.com"));
        order.AddLine(new Sku("CASE-01"), new Quantity(1), Money.Vnd(150_000m)).ShouldSucceed();
        order.Place().ShouldSucceed();
        order.PullDomainEvents();
        await orders.AddAsync(order, Ct);
        var events = new RecordingDispatcher();

        (await new CancelOrderHandler(orders, new ShopFlow.Ordering.Infrastructure.Persistence.InMemoryUnitOfWork(
            orders, new(), new(), new(), events, new(), new())).HandleAsync(BySupport(order.Id.Value), Ct)).ShouldSucceed();

        events.Dispatched.ShouldHaveSingleItem().ShouldBeOfType<OrderCancelled>();
    }

    private sealed record NobodyHandlesMe : ICommand<Result>;

    [Fact]
    public async Task A_command_without_a_handler_is_a_wiring_bug_not_a_business_error() =>
        await Should.ThrowAsync<InvalidOperationException>(() => Dispatcher.SendAsync(new NobodyHandlesMe()));

    [Fact]
    public void Domain_event_handlers_are_registered_by_scanning_too() =>
        // Email + empty the cart (Lab 16). Lab 27 had a third one publishing to the bus after the commit; since Lab 28
        // the unit of work writes the integration event to the OUTBOX before the commit instead.
        _services.CreateScope().ServiceProvider.GetServices<IDomainEventHandler<OrderPlaced>>().Count().ShouldBe(2);
}
