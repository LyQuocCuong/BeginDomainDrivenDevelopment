extern alias inventory;
using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using InventoryServiceEntryPoint = inventory::ShopFlow.Inventory.Service.InventoryServiceEntryPoint;

namespace ShopFlow.Microservices.Tests;

/// <summary>Lab 35 — one code base, two deployments: Inventory in the monolith, or Inventory as a service.</summary>
public sealed class DeploymentTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Monolith : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Testing");
    }

    [Fact]
    public async Task By_default_Inventory_still_runs_inside_the_monolith()
    {
        await using var monolith = new Monolith();

        (await monolith.CreateClient().GetAsync("/api/v1/inventory/CASE-01", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_Inventory_service_serves_the_same_endpoints_on_its_own()
    {
        await using var service = new InventoryService();

        (await service.CreateClient().GetAsync("/api/v1/inventory/CASE-01", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public void A_remote_Inventory_without_a_message_broker_refuses_to_start()
    {
        using var api = new ApiWithRemoteInventory(() => new HttpClientHandler(), new Dictionary<string, string?>());

        Should.Throw<InvalidOperationException>(() => api.CreateClient()).Message.ShouldContain("no message broker");
    }

    [Fact]
    public void A_remote_Inventory_and_the_in_process_stock_gate_of_the_strangler_refuse_to_start()
    {
        using var api = new ApiWithRemoteInventory(() => new HttpClientHandler(), new Dictionary<string, string?>
        {
            ["ConnectionStrings:RabbitMq"] = "amqp://guest:guest@localhost:1",
            ["Strangler:LegacyBaseAddress"] = "http://legacy.test",
            ["Strangler:Stock"] = "New",
        });

        Should.Throw<InvalidOperationException>(() => api.CreateClient()).Message.ShouldContain("Strangler:Stock");
    }

    /// <summary>
    /// The point of the modular monolith (Lab 27): extracting Inventory needed NO change to Inventory's code — and the
    /// service it became does not know Ordering exists. Its only links to the rest are its own contracts.
    /// </summary>
    [Fact]
    public void The_Inventory_service_does_not_know_Ordering()
    {
        var seen = new HashSet<string>();
        var pending = new Queue<Assembly>([typeof(InventoryServiceEntryPoint).Assembly]);
        while (pending.TryDequeue(out var assembly))
            foreach (var reference in assembly.GetReferencedAssemblies().Where(r => r.Name!.StartsWith("ShopFlow.", StringComparison.Ordinal)))
                if (seen.Add(reference.Name!))
                    pending.Enqueue(Assembly.Load(reference));

        seen.ShouldContain("ShopFlow.Inventory.Infrastructure");
        seen.Where(name => name.StartsWith("ShopFlow.Ordering", StringComparison.Ordinal) || name.StartsWith("ShopFlow.Catalog", StringComparison.Ordinal)
                           || name == "ShopFlow.Legacy").ShouldBeEmpty();
    }
}
