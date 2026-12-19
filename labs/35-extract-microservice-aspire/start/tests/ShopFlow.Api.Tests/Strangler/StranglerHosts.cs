extern alias legacy;

using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Bootstrapper.Strangler;
using LegacyEntryPoint = legacy::ShopFlow.Legacy.LegacyEntryPoint;

namespace ShopFlow.Api.Tests.Strangler;

/// <summary>
/// Lab 34: the legacy app of Lab 00, in memory, with its own throw-away SQLite file and its seed data
/// (product 1 = IP16-128 stock 1, 2 = APP-PRO2 stock 10, 3 = CBL-USBC stock 100, coupon SALE10).
/// </summary>
public sealed class LegacyServer : WebApplicationFactory<LegacyEntryPoint>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"shopflow-legacy-{Guid.NewGuid():N}.db");

    public const int IPhone = 1, AirPods = 2, Cable = 3;

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:Shop", $"Data Source={_dbPath};Pooling=False");

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        try { File.Delete(_dbPath); } catch (IOException) { /* best effort */ }
    }
}

/// <summary>
/// Lab 34: the NEW host with its strangler facade, in front of a <see cref="LegacyServer"/>. The facade reaches the
/// legacy app through the "legacy" HttpClient, whose handler is swapped for the in-memory server here.
/// </summary>
public sealed class StranglerApi(LegacyServer legacy, Owner stock = Owner.New, Action<IServiceCollection>? services = null)
    : WebApplicationFactory<Program>
{
    public LegacyServer Legacy => legacy;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing")   // in-memory modules, as in ShopFlowApi
            .UseSetting("Strangler:LegacyBaseAddress", "http://legacy.test")
            .UseSetting("Strangler:Stock", stock.ToString())
            .ConfigureTestServices(s =>
            {
                s.AddHttpClient(LegacyApi.ClientName).ConfigurePrimaryHttpMessageHandler(() => legacy.Server.CreateHandler());
                services?.Invoke(s);
            });
    }

    /// <summary>The cutover: Inventory is loaded with the legacy stock (LegacyStockSync, not a dry run).</summary>
    public async Task<JsonArray> SyncStockAsync(bool dryRun = false)
    {
        var response = await CreateClient().PostAsync($"/api/strangler/stock/sync?dryRun={dryRun}", null, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonArray>(TestContext.Current.CancellationToken))!;
    }
}

/// <summary>What a client saw: one line per request — method, path, status, and the body (JSON without timestamps).</summary>
public static class Transcript
{
    public static async Task<string> LineAsync(HttpClient client, HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        }
        catch (Exception)
        {
            // In memory, an exception the legacy app does not handle reaches the caller as an exception; a real client
            // would get a 500 (and does, through the facade).
            return $"{method} {path} → 5xx";
        }
        using var _ = response;
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var status = (int)response.StatusCode;
        // A server error is compared as "5xx" only: its page is a stack trace, and the same crash is a 500 straight from
        // the legacy app but a 502 when YARP forwards it in memory (an exception, not a response, reaches the proxy).
        return status >= 500 ? $"{method} {path} → 5xx" : $"{method} {path} → {status} {Normalize(text)}";
    }

    private static string Normalize(string text)
    {
        try
        {
            var node = JsonNode.Parse(text);
            Strip(node);
            return node?.ToJsonString() ?? "";
        }
        catch (JsonException)
        {
            return text;   // the legacy app answers some errors with plain text ("Order must have items")
        }
    }

    private static void Strip(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject o:
                o.Remove("createdAt");   // "now" differs between two runs, by definition
                o.Remove("traceId");     // so does the id of each request (in ProblemDetails)
                foreach (var (_, child) in o) Strip(child);
                break;
            case JsonArray a:
                foreach (var child in a) Strip(child);
                break;
        }
    }
}
