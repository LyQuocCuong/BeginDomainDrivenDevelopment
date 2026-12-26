using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.Bootstrapper.Realtime;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Orders;

namespace ShopFlow.Api.Tests;

/// <summary>
/// Lab 33 — "one bulk update killed the order grid". Every order that changes still raises its own domain event; the grids
/// must hear about a burst ONCE. Time is a FakeTimeProvider: the window closes when the test says so.
/// </summary>
public class OrderChangeBroadcasterTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _clock = new();
    private readonly OrderChangeFeed _feed = new();
    private readonly RecordingGrids _grids = new();
    private readonly OrderChangeBroadcaster _broadcaster;

    public OrderChangeBroadcasterTests() =>
        _broadcaster = new OrderChangeBroadcaster(_feed, _grids, _clock, NullLogger<OrderChangeBroadcaster>.Instance);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        await _broadcaster.StopAsync(CancellationToken.None);
        _broadcaster.Dispose();
    }

    private void Changed(int orders)
    {
        for (var i = 0; i < orders; i++) _feed.Report(OrderId.New());
    }

    /// <summary>Moves the clock in small steps; the real pause lets the background loop see each of them.</summary>
    private async Task LetPass(TimeSpan time)
    {
        var step = TimeSpan.FromMilliseconds(100);
        for (var passed = TimeSpan.Zero; passed < time; passed += step)
        {
            _clock.Advance(step);
            await Task.Delay(5, Ct);
        }
    }

    private async Task<OrderListChange[]> MessagesOnceQuiet()
    {
        for (var i = 0; i < 200 && _grids.Messages.IsEmpty; i++) await LetPass(TimeSpan.FromMilliseconds(100));
        await LetPass(OrderChangeBroadcaster.Window * 3);   // anything that would still follow has followed
        return [.. _grids.Messages];
    }

    [Fact]
    public async Task A_burst_of_changes_is_ONE_message()
    {
        Changed(orders: 100);
        await _broadcaster.StartAsync(Ct);

        var message = (await MessagesOnceQuiet()).ShouldHaveSingleItem();

        message.Count.ShouldBe(100);
        message.OrderIds!.Count.ShouldBe(100);
    }

    [Fact]
    public async Task An_order_that_changed_three_times_is_listed_once()
    {
        var order = OrderId.New();
        _feed.Report(order);
        _feed.Report(order);
        _feed.Report(order);
        await _broadcaster.StartAsync(Ct);

        (await MessagesOnceQuiet()).ShouldHaveSingleItem().OrderIds.ShouldBe([order.Value]);
    }

    [Fact]
    public async Task Too_many_changes_to_list_just_say_reload()
    {
        Changed(orders: OrderChangeBroadcaster.MaxListedOrders + 1);
        await _broadcaster.StartAsync(Ct);

        var message = (await MessagesOnceQuiet()).ShouldHaveSingleItem();

        message.Count.ShouldBe(OrderChangeBroadcaster.MaxListedOrders + 1);
        message.OrderIds.ShouldBeNull();
    }

    [Fact]
    public async Task Changes_that_never_stop_are_still_announced()
    {
        // An order changes every 100 ms and it never gets quiet. Waiting for silence (a debounce) would never send anything.
        await _broadcaster.StartAsync(Ct);

        for (var i = 0; i < 200 && _grids.Messages.Count < 2; i++)
        {
            Changed(orders: 1);
            await LetPass(TimeSpan.FromMilliseconds(100));
        }

        _grids.Messages.Count.ShouldBeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task A_broadcast_that_fails_does_not_silence_the_next_one()
    {
        _grids.FailNext = true;
        Changed(orders: 1);
        await _broadcaster.StartAsync(Ct);
        for (var i = 0; i < 200 && _grids.FailNext; i++) await LetPass(TimeSpan.FromMilliseconds(100));

        Changed(orders: 1);

        (await MessagesOnceQuiet()).ShouldHaveSingleItem();
    }

    /// <summary>Stands in for SignalR: records what every connected grid would receive.</summary>
    private sealed class RecordingGrids : IHubContext<OrdersHub, IOrderListClient>, IHubClients<IOrderListClient>, IOrderListClient
    {
        public ConcurrentQueue<OrderListChange> Messages { get; } = new();
        public volatile bool FailNext;

        public Task OrdersChanged(OrderListChange change)
        {
            if (FailNext)
            {
                FailNext = false;
                throw new InvalidOperationException("The backplane is down.");
            }
            Messages.Enqueue(change);
            return Task.CompletedTask;
        }

        public IHubClients<IOrderListClient> Clients => this;
        public IOrderListClient All => this;

        public IGroupManager Groups => throw new NotSupportedException();
        public IOrderListClient AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
        public IOrderListClient Client(string connectionId) => throw new NotSupportedException();
        IOrderListClient IHubClients<IOrderListClient>.Clients(IReadOnlyList<string> connectionIds) => throw new NotSupportedException();
        public IOrderListClient Group(string groupName) => throw new NotSupportedException();
        public IOrderListClient GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
        IOrderListClient IHubClients<IOrderListClient>.Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
        public IOrderListClient User(string userId) => throw new NotSupportedException();
        public IOrderListClient Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
    }
}

/// <summary>The whole way: HTTP request → use case → domain events → broadcaster → a real SignalR client.</summary>
public class OrderGridUpdateTests(ShopFlowApi api) : IClassFixture<ShopFlowApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Cancelling_100_overdue_orders_tells_an_open_grid_once()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var host = api.WithWebHostBuilder(b =>
            b.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var client = host.CreateClient();
        var orders = host.Services.GetRequiredService<IOrderRepository>();
        for (var i = 0; i < 100; i++)
        {
            var order = OrderBuilder.AnOrder().WithLine("CASE-01").PlacedAt(clock.GetUtcNow().AddDays(-2)).Build();
            order.PullDomainEvents();   // placed two days ago: long announced
            await orders.AddAsync(order, Ct);
        }

        await using var grid = new HubConnectionBuilder()
            .WithUrl(new Uri(host.Server.BaseAddress, "hubs/orders"), options =>
            {
                options.HttpMessageHandlerFactory = _ => host.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;   // the in-memory test server has no real sockets
            })
            .Build();
        var messages = new ConcurrentQueue<OrderListChange>();
        grid.On<OrderListChange>(nameof(IOrderListClient.OrdersChanged), messages.Enqueue);
        await grid.StartAsync(Ct);

        var response = await client.PostAsync("/api/v1/orders/cancel-overdue", null, Ct);
        var report = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        report.GetProperty("cancelled").GetArrayLength().ShouldBe(100);   // 100 transactions, 100 domain events…

        await Eventually.Until(() =>
        {
            clock.Advance(OrderChangeBroadcaster.Window);
            return Task.FromResult(messages.Count);
        }, count => count > 0);

        var message = messages.ShouldHaveSingleItem();   // …one message
        message.Count.ShouldBe(100);
        message.OrderIds!.Count.ShouldBe(100);
    }

    [Fact]
    public void Every_domain_event_of_an_order_reaches_the_grid()
    {
        // A new order event that nobody reports = a grid that silently shows an old status.
        using var scope = api.Services.CreateScope();
        var events = typeof(OrderPlaced).Assembly.GetTypes()
            .Where(t => typeof(IDomainEvent).IsAssignableFrom(t) && t.Namespace == typeof(OrderPlaced).Namespace)
            .ToList();
        events.Count.ShouldBeGreaterThanOrEqualTo(10);

        events.Where(e => !scope.ServiceProvider.GetServices(typeof(IDomainEventHandler<>).MakeGenericType(e)).Any(h => h is ReportOrderChange))
            .Select(e => e.Name).ShouldBeEmpty();
    }
}
