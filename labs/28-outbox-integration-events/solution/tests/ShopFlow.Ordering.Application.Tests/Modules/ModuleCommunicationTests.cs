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
using ShopFlow.Ordering.Infrastructure.Outbox;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Application.Tests.Modules;

/// <summary>
/// Lab 27: Ordering, Catalog and Inventory composed like the Bootstrapper does it (in memory). Ordering talks to
/// Inventory twice: a SYNCHRONOUS question before placing (IInventoryModule.FindShortagesAsync) and an ASYNCHRONOUS fact
/// after committing (OrderPlacedIntegrationEvent → Inventory reserves). Assertions go through Inventory's CONTRACT too.
/// Lab 28: the fact now travels through Ordering's OUTBOX — nothing happens in Inventory until the relay runs
/// (<see cref="RelayOutbox"/>; in the API a background service does it every few seconds).
/// </summary>
public class ModuleCommunicationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal static ServiceProvider Compose(Action<IServiceCollection>? extra = null)
    {
        var services = new ServiceCollection()
            .AddCatalogModule()
            .AddInventoryModule()
            .AddOrderingModule()
            .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)));
        extra?.Invoke(services);
        return services.BuildServiceProvider();
    }

    internal static async Task<Guid> CustomerWithCart(IServiceProvider services, string sku, int quantity)
    {
        var customer = CustomerMother.Unique();
        await services.GetRequiredService<ICustomerRepository>().AddAsync(customer, Ct);
        var cart = Cart.StartFor(customer.Id);
        cart.AddItem(new Sku(sku), new Quantity(quantity));
        await services.GetRequiredService<ICartRepository>().AddAsync(cart, Ct);
        return customer.Id.Value;
    }

    internal static async Task<Result<Guid>> Checkout(IServiceProvider services, Guid customerId)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(new CheckoutCartCommand(customerId), Ct);
    }

    /// <summary>What the background relay does on its next tick.</summary>
    internal static async Task<int> RelayOutbox(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OutboxProcessor<IOrderingOutbox>>().ProcessPendingAsync(Ct);
    }

    internal static async Task<StockLevel> Stock(IServiceProvider services, string sku)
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
        (await Stock(services, "IP16-128")).Reserved.ShouldBe(0);   // eventual consistency: not yet…

        await RelayOutbox(services);

        var stock = await Stock(services, "IP16-128");
        stock.Reserved.ShouldBe(3);                                  // …now
        stock.Available.ShouldBe(47);   // 50 in the demo stock
    }

    [Fact]
    public async Task Cancelling_the_order_gives_the_stock_back()
    {
        await using var services = Compose();
        var customer = await CustomerWithCart(services, "IP16-128", 3);
        var orderId = (await Checkout(services, customer)).ShouldSucceed();
        await RelayOutbox(services);

        await using (var scope = services.CreateAsyncScope())
            (await scope.ServiceProvider.GetRequiredService<IDispatcher>()
                .SendAsync(new CancelOrderCommand(orderId, CustomerId: customer), Ct)).ShouldSucceed();
        await RelayOutbox(services);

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
        await RelayOutbox(services);

        var published = spy.Received.ShouldHaveSingleItem();
        published.OrderId.ShouldBe(orderId);
        published.Items.ShouldBe([new OrderedItem("CASE-01", 2)]);
    }

    internal sealed class SpyOnOrderPlaced : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
    {
        public List<OrderPlacedIntegrationEvent> Received { get; } = [];

        public Task HandleAsync(OrderPlacedIntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            Received.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }
}
