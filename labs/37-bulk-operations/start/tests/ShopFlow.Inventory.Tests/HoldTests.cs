using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Inventory.Application;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Domain;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.SharedKernel;

namespace ShopFlow.Inventory.Tests;

/// <summary>Lab 34 — synchronous holds without expiry, for the strangler facade of the legacy order API.</summary>
public sealed class HoldTests : IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 20, 8, 0, 0, TimeSpan.Zero));
    private readonly ServiceProvider _services;

    public HoldTests() =>
        _services = new ServiceCollection().AddSingleton<TimeProvider>(_clock).AddInventoryModule().BuildServiceProvider();

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    private async Task<T> Send<T>(ICommand<T> command)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(command, Ct);
    }

    private async Task<StockItem> Item(string sku)
    {
        await using var scope = _services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IStockItemRepository>().FindAsync(new Sku(sku), Ct))!;
    }

    private static readonly Guid Order = Guid.NewGuid();

    [Fact]
    public async Task A_hold_takes_the_units_and_never_expires()
    {
        (await Send(new HoldStockCommand(Order, [new StockLine("IP16-PRO-1TB", 2)]))).IsSuccess.ShouldBeTrue();

        _clock.Advance(TimeSpan.FromDays(365));
        (await Send(new HoldStockCommand(Guid.NewGuid(), [new StockLine("IP16-PRO-1TB", 1)]))).IsFailure.ShouldBeTrue();
        (await Item("IP16-PRO-1TB")).Reservations.ShouldHaveSingleItem().HoldUntil.ShouldBeNull();
    }

    [Fact]
    public async Task A_hold_is_all_lines_or_none()
    {
        var held = await Send(new HoldStockCommand(Order, [new StockLine("CASE-01", 1), new StockLine("IP16-PRO-1TB", 3)]));

        held.Error.Code.ShouldBe("inventory.cannot_hold");
        (await Item("CASE-01")).Reserved.ShouldBe(0);
    }

    [Fact]
    public async Task Holding_again_for_the_same_order_changes_nothing()
    {
        await Send(new HoldStockCommand(Order, [new StockLine("IP16-PRO-1TB", 2)]));

        (await Send(new HoldStockCommand(Order, [new StockLine("IP16-PRO-1TB", 2)]))).IsSuccess.ShouldBeTrue();
        (await Item("IP16-PRO-1TB")).Reserved.ShouldBe(2);
    }

    [Fact]
    public async Task Releasing_says_how_many_units_came_back_and_nothing_the_second_time()
    {
        await Send(new HoldStockCommand(Order, [new StockLine("APP-PRO2", 4)]));

        (await Send(new ReleaseHoldCommand(Order, ["APP-PRO2"], "cancelled"))).Value.ShouldBe(4);
        (await Send(new ReleaseHoldCommand(Order, ["APP-PRO2"], "cancelled"))).Value.ShouldBe(0);
        (await Item("APP-PRO2")).Available.ShouldBe(500);
    }
}
