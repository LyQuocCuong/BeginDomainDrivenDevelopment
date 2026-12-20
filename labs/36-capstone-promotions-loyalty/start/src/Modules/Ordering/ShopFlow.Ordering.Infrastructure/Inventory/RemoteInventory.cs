using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;
using Polly.Timeout;
using ShopFlow.Inventory.Contracts;

namespace ShopFlow.Ordering.Infrastructure.Inventory;

/// <summary>
/// Lab 35: how Ordering protects itself from a remote Inventory. Black Friday numbers for the checkout's stock check:
/// <list type="bullet">
///   <item><b>Timeout</b> — a slow answer is no answer. 2 s, then give up (the default HttpClient waits 100 s, holding a
///   thread, a connection and the customer).</item>
///   <item><b>Circuit breaker</b> — when half the recent calls fail, stop calling for a while: a struggling service gets
///   room to recover instead of a growing queue, and the checkout stops paying the timeout on every request.</item>
///   <item><b>No retry</b> — retrying an overloaded service multiplies its load (a retry storm). The check can be
///   skipped instead, because it is only ADVISORY: the saga's reservation (Lab 31) is the real decision.</item>
/// </list>
/// </summary>
public sealed record RemoteInventoryOptions(Uri BaseAddress)
{
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(2);
    public int MinimumThroughput { get; init; } = 5;
    public double FailureRatio { get; init; } = 0.5;
    public TimeSpan SamplingDuration { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan BreakDuration { get; init; } = TimeSpan.FromSeconds(15);
}

public static class RemoteInventoryRegistration
{
    public const string ClientName = "inventory";

    /// <summary>
    /// Inventory as a SERVICE: <see cref="IInventoryModule"/> is answered over HTTP by the Inventory service, instead of
    /// in process by the module. Ordering's code does not change — it never knew where the answer came from.
    /// </summary>
    public static IServiceCollection AddRemoteInventory(this IServiceCollection services, RemoteInventoryOptions options)
    {
        services.AddHttpClient<IInventoryModule, RemoteInventory>(ClientName, http => http.BaseAddress = options.BaseAddress)
            // Outermost first: the breaker sees every timeout as a failure.
            .AddResilienceHandler("inventory-stock-check", pipeline => pipeline
                .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    MinimumThroughput = options.MinimumThroughput,
                    FailureRatio = options.FailureRatio,
                    SamplingDuration = options.SamplingDuration,
                    BreakDuration = options.BreakDuration,
                })
                .AddTimeout(options.Timeout));
        return services;
    }
}

/// <summary>An adapter (Lab 11) for a port Ordering already had: the module's contract, now answered over the wire.</summary>
internal sealed class RemoteInventory(HttpClient http, ILogger<RemoteInventory> logger) : IInventoryModule
{
    public async Task<IReadOnlyList<StockShortage>> FindShortagesAsync(IReadOnlyCollection<RequestedItem> items, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(InventoryRoutes.Availability, new AvailabilityRequest([.. items]), ct);
            response.EnsureSuccessStatusCode();
            // TOLERANT READER: only the fields Ordering needs are read; a field Inventory adds tomorrow is ignored.
            var reply = await response.Content.ReadFromJsonAsync<AvailabilityReply>(ct);
            return reply?.Shortages ?? [];
        }
        catch (Exception e) when (IsInventoryUnavailable(e, ct))
        {
            // FAIL OPEN, on purpose: without an answer the order is placed anyway and the reservation decides a moment
            // later (refused → the saga cancels the order and tells the customer). The checkout stays up.
            logger.LogWarning("Inventory did not answer the stock check ({Reason}); the reservation will decide.", e.GetType().Name);
            return [];
        }
    }

    public async Task<StockLevel?> GetStockLevelAsync(string sku, CancellationToken ct = default)
    {
        // Not advisory: whoever asks for a level wants the number — no fallback, the failure goes to the caller.
        using var response = await http.GetAsync(InventoryRoutes.StockLevelOf(sku), ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<StockLevel>(ct);
    }

    private static bool IsInventoryUnavailable(Exception e, CancellationToken ct) =>
        e is HttpRequestException or TimeoutRejectedException or BrokenCircuitException
        || (e is TaskCanceledException && !ct.IsCancellationRequested);
}
