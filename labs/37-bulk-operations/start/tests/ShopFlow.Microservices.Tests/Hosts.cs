extern alias inventory;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Ordering.Infrastructure.Inventory;
using InventoryServiceEntryPoint = inventory::ShopFlow.Inventory.Service.InventoryServiceEntryPoint;

namespace ShopFlow.Microservices.Tests;

/// <summary>The Inventory SERVICE in memory. No settings → in-memory event store and local queues (fast tests).</summary>
public sealed class InventoryService(IReadOnlyDictionary<string, string?>? settings = null)
    : WebApplicationFactory<InventoryServiceEntryPoint>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
            builder.UseSetting(key, value);
    }
}

/// <summary>The API (Ordering + Catalog) with Inventory REMOTE: its "inventory" client is wired to <paramref name="inventoryHandler"/>.</summary>
public sealed class ApiWithRemoteInventory(Func<HttpMessageHandler> inventoryHandler, IReadOnlyDictionary<string, string?> settings)
    : WebApplicationFactory<Program>
{
    public const string InventoryAddress = "http://inventory.test";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Inventory:BaseAddress", InventoryAddress);
        foreach (var (key, value) in settings)
            builder.UseSetting(key, value);
        builder.ConfigureTestServices(services => services
            .AddHttpClient(RemoteInventoryRegistration.ClientName)
            .ConfigurePrimaryHttpMessageHandler(inventoryHandler));
    }
}

/// <summary>
/// A network you can cut: forwards to the Inventory service while it is "up"; throws what a refused connection throws
/// while it is "down". <see cref="Reconnect"/> points it at a NEW instance of the service (after a restart).
/// </summary>
public sealed class Network(HttpMessageHandler service) : HttpMessageHandler
{
    private HttpMessageInvoker _service = new(service, disposeHandler: false);
    private int _calls;

    public bool InventoryIsDown { get; set; }
    public int Calls => _calls;

    public void Reconnect(HttpMessageHandler service) => _service = new HttpMessageInvoker(service, disposeHandler: false);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref _calls);
        return InventoryIsDown
            ? throw new HttpRequestException("No connection could be made (inventory is down).", null, HttpStatusCode.ServiceUnavailable)
            : _service.SendAsync(request, ct);
    }

    protected override void Dispose(bool disposing) { }   // shared by every client the factory builds
}

/// <summary>Answers every request with the same canned response, after an optional delay (honouring cancellation).</summary>
public sealed class StubInventory(Func<HttpResponseMessage> respond, TimeSpan? delay = null) : HttpMessageHandler
{
    private int _calls;
    public int Calls => _calls;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref _calls);
        if (delay is { } wait) await Task.Delay(wait, ct);
        return respond();
    }

    protected override void Dispose(bool disposing) { }
}
