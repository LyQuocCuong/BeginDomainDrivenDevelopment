using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ShopFlow.Api.Tests;

/// <summary>
/// The real API in memory (routing, JSON, filters, error handling) — but with the in-memory adapters: environment
/// "Testing" has no connection string. Lab 20 runs the same kind of tests against PostgreSQL.
/// To swap a service for one test: <c>api.WithWebHostBuilder(b =&gt; b.ConfigureServices(…))</c>.
/// </summary>
public sealed class ShopFlowApi : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Outbox:PollingIntervalMs", "50");   // Lab 28: the relay polls fast in tests
    }
}
