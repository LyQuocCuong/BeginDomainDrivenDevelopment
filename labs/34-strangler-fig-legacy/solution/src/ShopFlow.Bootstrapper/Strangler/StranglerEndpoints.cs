using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Yarp.ReverseProxy.Forwarder;

namespace ShopFlow.Bootstrapper.Strangler;

/// <summary>
/// Lab 34 — the FACADE. Order of business:
/// <list type="number">
///   <item>Step 0: every legacy URL is FORWARDED (YARP direct forwarding) — the facade is in place and changes nothing;
///   the characterization tests of Lab 00 pass through it unchanged.</item>
///   <item>Step 1 (Stock = New): the stock routes are INTERCEPTED by <see cref="LegacyStockGate"/>; everything else is
///   still forwarded (orders, prices, coupons, addresses, the back office).</item>
///   <item>Next steps (not in this lab): orders + pricing, then the back office — until nothing is forwarded and the
///   legacy app can be switched off.</item>
/// </list>
/// </summary>
public static class StranglerEndpoints
{
    public static IServiceCollection AddStranglerFacade(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(StranglerOptions.Section);
        services.Configure<StranglerOptions>(section);
        var legacyBase = section.Get<StranglerOptions>()?.LegacyBaseAddress;

        services.AddHttpForwarder();
        services.AddHttpClient<LegacyApi>(LegacyApi.ClientName, http => http.BaseAddress = legacyBase)
            // What YARP recommends for a proxy's outgoing connections: no cookies shared between users, no redirects
            // followed for the client, bodies passed on as they are.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                UseCookies = false,
                AllowAutoRedirect = false,
                AutomaticDecompression = System.Net.DecompressionMethods.None,
                UseProxy = false,
            });
        services.AddScoped<LegacyStockGate>();
        services.AddScoped<LegacyStockSync>();
        return services;
    }

    public static IEndpointRouteBuilder MapStranglerFacade(this IEndpointRouteBuilder app)
    {
        var options = app.ServiceProvider.GetRequiredService<IOptions<StranglerOptions>>().Value;
        if (options.LegacyBaseAddress is null) return app;   // no legacy app configured: no facade

        var stockIsNew = options.Stock == Owner.New;
        if (stockIsNew)
        {
            var stock = app.MapGroup("/api").WithTags("Strangler: stock (new)");
            stock.MapGet("/products", (LegacyStockGate gate, CancellationToken ct) => gate.ListProductsAsync(ct));
            stock.MapPost("/orders", (JsonObject? body, LegacyStockGate gate, CancellationToken ct) => gate.PlaceOrderAsync(body, ct));
            stock.MapPost("/orders/{id:int}/cancel", (int id, LegacyStockGate gate, CancellationToken ct) => gate.CancelOrderAsync(id, ct));
            stock.MapPost("/import/marketplace-orders", (JsonArray? orders, LegacyStockGate gate, HttpResponse response, CancellationToken ct) =>
                gate.ImportMarketplaceOrdersAsync(orders, response, ct));
        }

        // The cutover tool (not part of the legacy contract).
        app.MapPost("/api/strangler/stock/sync", async (bool? dryRun, LegacyStockSync sync, CancellationToken ct) =>
            Results.Ok(await sync.RunAsync(dryRun ?? true, ct))).WithTags("Strangler");

        // Everything else of the legacy contract: forwarded as it is. Templates the interception above already owns
        // are left out (two endpoints for the same URL and method would be ambiguous); catch-alls lose to them anyway.
        var forwarded = new List<string> { "/api/orders/{**rest}", "/api/import/{**rest}", "/api/admin/{**rest}" };
        if (!stockIsNew) forwarded.AddRange(["/api/products", "/api/orders"]);
        foreach (var pattern in forwarded)
            app.Map(pattern, ForwardToLegacyAsync).WithTags("Strangler: legacy (forwarded)");
        return app;
    }

    private static async Task ForwardToLegacyAsync(
        HttpContext context, IHttpForwarder forwarder, IHttpMessageHandlerFactory handlers, IOptions<StranglerOptions> options)
    {
        using var invoker = new HttpMessageInvoker(handlers.CreateHandler(LegacyApi.ClientName), disposeHandler: false);
        // Path and query are appended to the legacy address; method, headers and body go as they came. The legacy
        // app down → 502 Bad Gateway, written by YARP.
        await forwarder.SendAsync(context, options.Value.LegacyBaseAddress!.ToString(), invoker, ForwarderRequestConfig.Empty,
            HttpTransformer.Default);
    }
}
