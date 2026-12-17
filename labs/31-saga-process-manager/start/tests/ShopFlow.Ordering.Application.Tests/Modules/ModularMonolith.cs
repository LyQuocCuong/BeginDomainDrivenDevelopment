using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Contracts;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Messaging;
using ShopFlow.SharedKernel;
using Wolverine;
using Wolverine.Tracking;

namespace ShopFlow.Ordering.Application.Tests.Modules;

/// <summary>
/// Lab 29: Ordering, Catalog and Inventory composed like the Bootstrapper does it — in memory, but with a REAL Wolverine
/// runtime. No RabbitMQ: Wolverine routes the integration events to Inventory's handlers through local in-process
/// queues. Same handlers, same generated code, same retry policies; the API tests then add PostgreSQL and RabbitMQ.
/// </summary>
internal sealed class ModularMonolith : IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly IHost _host;

    private ModularMonolith(IHost host) => _host = host;

    public IServiceProvider Services => _host.Services;

    public static async Task<ModularMonolith> StartAsync(
        Action<IServiceCollection>? services = null, Action<WolverineOptions>? messaging = null)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Testing" });
        builder.Logging.ClearProviders();
        builder.Services
            .AddCatalogModule()
            .AddInventoryModule()
            .AddOrderingModule()
            .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)));
        services?.Invoke(builder.Services);

        var settings = new MessagingSettings();   // in memory, no broker
        builder.UseWolverine(opts =>
        {
            opts.UseShopFlowMessaging(settings).PublishOrderingEvents(settings).RunOrderFulfilment(settings).ConsumeInventoryCommands(settings);
            messaging?.Invoke(opts);
        });

        var host = builder.Build();
        await host.StartAsync(Ct);
        return new ModularMonolith(host);
    }

    /// <summary>
    /// Runs <paramref name="act"/> and waits until every message it caused — and every message THOSE caused — was handled,
    /// retried or dead-lettered (Wolverine's tracked session). No sleeps, no polling.
    /// </summary>
    public async Task<(T Result, ITrackedSession Messages)> TrackAsync<T>(Func<Task<T>> act)
    {
        T result = default!;
        var session = await _host.TrackActivity(TimeSpan.FromSeconds(30))
            .DoNotAssertOnExceptionsDetected()
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ => result = await act()));
        return (result, session);
    }

    public async Task<ITrackedSession> TrackAsync(Func<Task> act) =>
        (await TrackAsync(async () => { await act(); return true; })).Messages;

    /// <summary>Delivers an event AGAIN — as RabbitMQ does when an ack is lost — in a brand-new envelope.</summary>
    public Task<ITrackedSession> RedeliverAsync(object integrationEvent) =>
        TrackAsync(async () =>
        {
            await using var scope = Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IMessageBus>().PublishAsync(integrationEvent);
        });

    public IReadOnlyList<object> Published => Services.GetRequiredService<InMemoryIntegrationEventLog>().Published;

    public async Task<Guid> CustomerWithCartAsync(string sku, int quantity)
    {
        var customer = CustomerMother.Unique();
        await Services.GetRequiredService<ICustomerRepository>().AddAsync(customer, Ct);
        var cart = Cart.StartFor(customer.Id);
        cart.AddItem(new Sku(sku), new Quantity(quantity));
        await Services.GetRequiredService<ICartRepository>().AddAsync(cart, Ct);
        return customer.Id.Value;
    }

    public Task<(Result<Guid> Result, ITrackedSession Messages)> CheckoutAsync(Guid customerId) =>
        TrackAsync(() => SendAsync(new CheckoutCartCommand(customerId)));

    public Task<(Result Result, ITrackedSession Messages)> CancelAsync(Guid orderId, Guid customerId) =>
        TrackAsync(() => SendAsync(new CancelOrderCommand(orderId, CustomerId: customerId)));

    public async Task<StockLevel> StockAsync(string sku)
    {
        await using var scope = Services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IInventoryModule>().GetStockLevelAsync(sku, Ct)).ShouldNotBeNull();
    }

    private async Task<TResult> SendAsync<TResult>(ICommand<TResult> command)
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(command, Ct);
    }

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();
    }
}
