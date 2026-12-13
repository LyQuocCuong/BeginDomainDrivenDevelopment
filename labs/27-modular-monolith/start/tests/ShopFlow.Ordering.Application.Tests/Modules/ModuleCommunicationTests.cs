using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Contracts;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Application.Tests.Modules;

/// <summary>
/// Lab 27: Ordering, Catalog and Inventory composed like the Bootstrapper does it (in memory). Ordering talks to
/// Inventory twice: a SYNCHRONOUS question before placing (IInventoryModule.FindShortagesAsync) and an ASYNCHRONOUS fact
/// after committing (OrderPlacedIntegrationEvent → Inventory reserves). Assertions go through Inventory's CONTRACT too.
/// </summary>
public class ModuleCommunicationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ServiceProvider Compose(Action<IServiceCollection>? extra = null)
    {
        var services = new ServiceCollection()
            .AddCatalogModule()
            .AddInventoryModule()
            .AddOrderingModule()
            .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)));
        extra?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private static async Task<Guid> CustomerWithCart(IServiceProvider services, string sku, int quantity)
    {
        var customer = CustomerMother.Unique();
        await services.GetRequiredService<ICustomerRepository>().AddAsync(customer, Ct);
        var cart = Cart.StartFor(customer.Id);
        cart.AddItem(new Sku(sku), new Quantity(quantity));
        await services.GetRequiredService<ICartRepository>().AddAsync(cart, Ct);
        return customer.Id.Value;
    }

    private static async Task<Result<Guid>> Checkout(IServiceProvider services, Guid customerId)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(new CheckoutCartCommand(customerId), Ct);
    }

    private static async Task<StockLevel> Stock(IServiceProvider services, string sku)
    {
        await using var scope = services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IInventoryModule>().GetStockLevelAsync(sku, Ct)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Placing_an_order_reserves_its_stock_in_the_Inventory_module()
    {
        await using var services = Compose();
        var customer = await CustomerWithCart(services, "IP16-128", 3);

        (await Checkout(services, customer)).ShouldSucceed();

        var stock = await Stock(services, "IP16-128");
        stock.Reserved.ShouldBe(3);
        stock.Available.ShouldBe(47);   // 50 in the demo stock
    }

    [Fact]
    public async Task Cancelling_the_order_gives_the_stock_back()
    {
        await using var services = Compose();
        var customer = await CustomerWithCart(services, "IP16-128", 3);
        var orderId = (await Checkout(services, customer)).ShouldSucceed();

        await using (var scope = services.CreateAsyncScope())
            (await scope.ServiceProvider.GetRequiredService<IDispatcher>()
                .SendAsync(new CancelOrderCommand(orderId, CustomerId: customer), Ct)).ShouldSucceed();

        (await Stock(services, "IP16-128")).Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task An_order_for_more_than_the_stock_is_refused_before_it_is_placed()
    {
        await using var services = Compose();
        var customer = await CustomerWithCart(services, "IP16-PRO-1TB", 3);   // flash-sale item: only 2 in stock

        (await Checkout(services, customer)).ShouldFailWith("order.out_of_stock");

        (await Stock(services, "IP16-PRO-1TB")).Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task Ordering_publishes_the_lines_in_its_integration_event()
    {
        var spy = new SpyOnOrderPlaced();
        await using var services = Compose(s => s.AddSingleton<IIntegrationEventHandler<OrderPlacedIntegrationEvent>>(spy));
        var customer = await CustomerWithCart(services, "CASE-01", 2);

        var orderId = (await Checkout(services, customer)).ShouldSucceed();

        var published = spy.Received.ShouldHaveSingleItem();
        published.OrderId.ShouldBe(orderId);
        published.Items.ShouldBe([new OrderedItem("CASE-01", 2)]);
    }

    [Fact]
    public async Task A_failing_subscriber_does_not_fail_the_order_already_committed()
    {
        await using var services = Compose(s =>
            s.AddSingleton<IIntegrationEventHandler<OrderPlacedIntegrationEvent>, ExplodingSubscriber>());
        var customer = await CustomerWithCart(services, "CASE-01", 1);

        (await Checkout(services, customer)).ShouldSucceed();      // the order exists…
        (await Stock(services, "CASE-01")).Reserved.ShouldBe(1);    // …the other subscriber still ran
        // …and the exploding subscriber's event is LOST: only logged. Lab 28 (Outbox) makes it retryable.
    }

    private sealed class SpyOnOrderPlaced : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
    {
        public List<OrderPlacedIntegrationEvent> Received { get; } = [];

        public Task HandleAsync(OrderPlacedIntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            Received.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class ExplodingSubscriber : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
    {
        public Task HandleAsync(OrderPlacedIntegrationEvent integrationEvent, CancellationToken ct = default) =>
            throw new InvalidOperationException("analytics is down");
    }
}
