using Microsoft.Extensions.DependencyInjection;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.Inventory.Infrastructure;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.SharedKernel;
using ShopFlow.TestKit;

namespace ShopFlow.Inventory.Tests;

/// <summary>
/// The Inventory module tested on its own — no Ordering code at all. Its two doors: the public query contract
/// (IInventoryModule) and, since Lab 31, the COMMANDS it answers (ReserveStock, ConfirmReservation, ReleaseStock).
/// </summary>
public class InventoryModuleTests : IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly DateTimeOffset Now = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider _clock = new(Now);
    private readonly ServiceProvider _services;

    public InventoryModuleTests() =>
        _services = new ServiceCollection().AddSingleton<TimeProvider>(_clock).AddInventoryModule().BuildServiceProvider();

    private async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> act)
    {
        await using var scope = _services.CreateAsyncScope();
        return await act(scope.ServiceProvider);
    }

    private Task<IReadOnlyList<StockShortage>> Shortages(params RequestedItem[] items) =>
        InScope(sp => sp.GetRequiredService<IInventoryModule>().FindShortagesAsync(items, Ct));

    private Task<StockLevel?> Level(string sku) =>
        InScope(sp => sp.GetRequiredService<IInventoryModule>().GetStockLevelAsync(sku, Ct));

    // Lab 31: in production Wolverine delivers these commands from RabbitMQ and sends the reply back; here the handlers
    // are called the way Wolverine does it.
    private static readonly System.Reflection.Assembly Handlers = typeof(ReserveStockHandler).Assembly;

    private Task<StockReply> Reserve(Guid orderId, params StockLine[] items) =>
        Send(new ReserveStock(Guid.NewGuid(), orderId, items, _clock.GetUtcNow().AddHours(25)));

    private Task<StockReply> Send<TCommand>(TCommand command) where TCommand : class =>
        _services.SendAsync<TCommand, StockReply>(Handlers, command, Ct);

    private Task Release(Guid orderId, params StockLine[] items) =>
        _services.SendAsync(Handlers, new ReleaseStock(Guid.NewGuid(), orderId, items, "cancelled"), Ct);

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
    public async Task ReserveStock_holds_every_line_and_says_so()
    {
        var orderId = Guid.NewGuid();

        var reply = await Reserve(orderId, new StockLine("IP16-128", 2), new StockLine("CASE-01", 1));

        reply.ShouldBeOfType<ReservationMade>().OrderId.ShouldBe(orderId);
        (await Level("IP16-128"))!.Reserved.ShouldBe(2);
        (await Level("CASE-01"))!.Reserved.ShouldBe(1);
    }

    [Fact]
    public async Task A_reservation_is_all_or_nothing()
    {
        // IP16-128 could be held, IP16-PRO-1TB cannot (2 in stock): nothing is reserved at all.
        var reply = await Reserve(Guid.NewGuid(), new StockLine("IP16-128", 2), new StockLine("IP16-PRO-1TB", 5));

        reply.ShouldBeOfType<ReservationRefused>().Reason.ShouldContain("IP16-PRO-1TB");
        (await Level("IP16-128"))!.Reserved.ShouldBe(0);
        (await Level("IP16-PRO-1TB"))!.Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task A_redelivered_command_holds_nothing_more_but_is_answered_again()
    {
        var command = new ReserveStock(Guid.NewGuid(), Guid.NewGuid(), [new StockLine("IP16-128", 2)], Now.AddHours(25));

        await Send(command);
        var again = await Send(command);   // the first reply was lost: the sender asks again with the same CommandId

        again.ShouldBeOfType<ReservationMade>();
        (await Level("IP16-128"))!.Reserved.ShouldBe(2);
    }

    [Fact]
    public async Task A_reservation_redelivered_after_its_release_does_not_hold_the_stock_again()
    {
        var command = new ReserveStock(Guid.NewGuid(), Guid.NewGuid(), [new StockLine("IP16-128", 2)], Now.AddHours(25));
        await Send(command);
        await Release(command.OrderId, new StockLine("IP16-128", 2));

        (await Send(command)).ShouldBeOfType<ReservationRefused>();   // the inbox remembers the CommandId

        (await Level("IP16-128"))!.Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task Releasing_twice_or_for_an_order_that_holds_nothing_is_harmless()
    {
        var orderId = Guid.NewGuid();
        await Reserve(orderId, new StockLine("IP16-128", 2));

        await Release(orderId, new StockLine("IP16-128", 2));
        await Release(orderId, new StockLine("IP16-128", 2));
        await Release(Guid.NewGuid(), new StockLine("IP16-128", 1));

        (await Level("IP16-128"))!.Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task A_hold_nobody_confirms_expires_and_the_units_can_be_sold_again()
    {
        // Reservation pattern: the PRO-1TB (2 in stock) held by an order whose process died — no release ever comes.
        await Reserve(Guid.NewGuid(), new StockLine("IP16-PRO-1TB", 2));
        (await Reserve(Guid.NewGuid(), new StockLine("IP16-PRO-1TB", 1))).ShouldBeOfType<ReservationRefused>();

        _clock.Advance(TimeSpan.FromHours(26));   // past HoldUntil

        (await Reserve(Guid.NewGuid(), new StockLine("IP16-PRO-1TB", 1))).ShouldBeOfType<ReservationMade>();
    }

    [Fact]
    public async Task Confirming_keeps_the_units_past_the_hold()
    {
        var orderId = Guid.NewGuid();
        await Reserve(orderId, new StockLine("IP16-PRO-1TB", 2));

        (await Send(new ConfirmReservation(Guid.NewGuid(), orderId, [new StockLine("IP16-PRO-1TB", 2)])))
            .ShouldBeOfType<ReservationConfirmed>();
        _clock.Advance(TimeSpan.FromHours(26));

        (await Reserve(Guid.NewGuid(), new StockLine("IP16-PRO-1TB", 1))).ShouldBeOfType<ReservationRefused>();   // still held
    }

    [Fact]
    public async Task An_expired_hold_is_taken_again_on_confirmation_when_the_units_are_still_there()
    {
        var orderId = Guid.NewGuid();
        await Reserve(orderId, new StockLine("IP16-128", 2));
        _clock.Advance(TimeSpan.FromHours(26));   // the payment came very late

        (await Send(new ConfirmReservation(Guid.NewGuid(), orderId, [new StockLine("IP16-128", 2)])))
            .ShouldBeOfType<ReservationConfirmed>();
        (await Level("IP16-128"))!.Reserved.ShouldBe(2);
    }

    [Fact]
    public async Task An_expired_hold_whose_units_were_sold_meanwhile_is_lost()
    {
        var late = Guid.NewGuid();
        await Reserve(late, new StockLine("IP16-PRO-1TB", 2));
        _clock.Advance(TimeSpan.FromHours(26));
        await Reserve(Guid.NewGuid(), new StockLine("IP16-PRO-1TB", 2));   // someone else got them

        (await Send(new ConfirmReservation(Guid.NewGuid(), late, [new StockLine("IP16-PRO-1TB", 2)])))
            .ShouldBeOfType<ReservationLost>();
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
        (await Level("IP16-128"))!.OnHand.ShouldBe(50);
        _services.GetRequiredService<InMemoryEventStreams>().Stream("IP16-128").Count.ShouldBe(1);   // no event was written
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    [Fact]
    public void Wolverine_handles_the_three_stock_commands_in_Inventory()
    {
        // Lab 31: Inventory.Infrastructure includes exactly these classes in Wolverine's handler discovery.
        ShopFlowMessaging.IntegrationEventHandlersIn(Handlers)
            .ShouldBe([typeof(ReserveStockHandler), typeof(ConfirmReservationHandler), typeof(ReleaseStockHandler)], ignoreOrder: true);
    }
}
