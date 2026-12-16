using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Contracts;
using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.SharedKernel;
using ShopFlow.TestKit;

namespace ShopFlow.Inventory.Tests;

/// <summary>
/// The Inventory module tested on its own — no Ordering code at all. Its two doors: the public contract
/// (IInventoryModule) and the integration events of Ordering it subscribes to (from ShopFlow.Ordering.Contracts).
/// </summary>
public class InventoryModuleTests : IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ServiceProvider _services = new ServiceCollection().AddInventoryModule().BuildServiceProvider();

    private async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> act)
    {
        await using var scope = _services.CreateAsyncScope();
        return await act(scope.ServiceProvider);
    }

    private Task<IReadOnlyList<StockShortage>> Shortages(params RequestedItem[] items) =>
        InScope(sp => sp.GetRequiredService<IInventoryModule>().FindShortagesAsync(items, Ct));

    private Task<StockLevel?> Level(string sku) =>
        InScope(sp => sp.GetRequiredService<IInventoryModule>().GetStockLevelAsync(sku, Ct));

    // Lab 29: in production Wolverine delivers these from RabbitMQ; here the handlers are called the way Wolverine does it.
    private Task Publish<TEvent>(TEvent integrationEvent) where TEvent : class =>
        _services.DeliverAsync(typeof(ReserveStockWhenOrderPlaced).Assembly, integrationEvent, Ct);

    private static OrderPlacedIntegrationEvent Placed(Guid orderId, params OrderedItem[] items) =>
        new(Guid.NewGuid(), orderId, Guid.NewGuid(), items, DateTimeOffset.UtcNow);

    [Fact]
    public async Task Shortages_lists_only_what_cannot_be_served()
    {
        var shortages = await Shortages(new RequestedItem("IP16-128", 3), new RequestedItem("IP16-PRO-1TB", 3));

        shortages.ShouldHaveSingleItem().ShouldBe(new StockShortage("IP16-PRO-1TB", 3, 2));
    }

    [Fact]
    public async Task The_same_SKU_on_two_lines_is_counted_together()
    {
        var shortages = await Shortages(new RequestedItem("IP16-PRO-1TB", 1), new RequestedItem("ip16-pro-1tb", 2));

        shortages.ShouldHaveSingleItem().Requested.ShouldBe(3);
    }

    [Fact]
    public async Task A_SKU_the_warehouse_does_not_track_is_not_available() =>
        (await Shortages(new RequestedItem("NEW-PHONE", 1))).ShouldHaveSingleItem().Available.ShouldBe(0);

    [Fact]
    public async Task An_order_placed_in_Ordering_reserves_every_line()
    {
        var orderId = Guid.NewGuid();

        await Publish(Placed(orderId, new OrderedItem("IP16-128", 2), new OrderedItem("CASE-01", 1)));

        (await Level("IP16-128"))!.Reserved.ShouldBe(2);
        (await Level("CASE-01"))!.Reserved.ShouldBe(1);
    }

    [Fact]
    public async Task A_reservation_is_all_or_nothing()
    {
        // IP16-128 could be held, IP16-PRO-1TB cannot (2 in stock): nothing is reserved at all.
        await Publish(Placed(Guid.NewGuid(), new OrderedItem("IP16-128", 2), new OrderedItem("IP16-PRO-1TB", 5)));

        (await Level("IP16-128"))!.Reserved.ShouldBe(0);
        (await Level("IP16-PRO-1TB"))!.Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task A_cancelled_order_releases_its_stock_even_when_the_event_arrives_twice()
    {
        var orderId = Guid.NewGuid();
        await Publish(Placed(orderId, new OrderedItem("IP16-128", 2)));
        var cancelled = new OrderCancelledIntegrationEvent(Guid.NewGuid(), orderId, [new OrderedItem("IP16-128", 2)], DateTimeOffset.UtcNow);

        await Publish(cancelled);
        await Publish(cancelled);

        (await Level("IP16-128"))!.Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task Receiving_goods_through_the_dispatcher_tracks_a_new_SKU()
    {
        var received = await InScope(sp => sp.GetRequiredService<IDispatcher>().SendAsync(new ReceiveStockCommand("NEW-PHONE", 10), Ct));

        received.IsSuccess.ShouldBeTrue();
        (await Level("NEW-PHONE"))!.Available.ShouldBe(10);
    }

    [Fact]
    public async Task Receiving_zero_units_is_rejected_by_validation()
    {
        var received = await InScope(sp => sp.GetRequiredService<IDispatcher>().SendAsync(new ReceiveStockCommand("IP16-128", 0), Ct));

        received.IsFailure.ShouldBeTrue();
        _services.GetRequiredService<InMemoryStockItemRepository>().All
            .Single(i => i.Sku == new Sku("IP16-128")).OnHand.ShouldBe(50);
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    [Fact]
    public void Wolverine_handles_both_Ordering_events_in_Inventory()
    {
        // Lab 29: Inventory.Infrastructure includes exactly these classes in Wolverine's handler discovery.
        ShopFlowMessaging.IntegrationEventHandlersIn(typeof(ReserveStockWhenOrderPlaced).Assembly)
            .ShouldBe([typeof(ReserveStockWhenOrderPlaced), typeof(ReleaseStockWhenOrderCancelled)], ignoreOrder: true);
    }
}
