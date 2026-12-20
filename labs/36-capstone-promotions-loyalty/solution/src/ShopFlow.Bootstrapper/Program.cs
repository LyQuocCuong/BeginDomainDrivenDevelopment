using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Bootstrapper;
using ShopFlow.Bootstrapper.Endpoints;
using ShopFlow.BuildingBlocks.Web;
using ShopFlow.Bootstrapper.Strangler;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Api;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Loyalty.Api;
using ShopFlow.Loyalty.Infrastructure;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Inventory;
using ShopFlow.Ordering.Infrastructure.Messaging;
using ShopFlow.Ordering.Infrastructure.Payments;
using ShopFlow.Ordering.Infrastructure.Payments.SaoPay;
using ShopFlow.Ordering.Infrastructure.Payments.ViXanh;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;
using ShopFlow.ServiceDefaults;
using Wolverine;

var builder = WebApplication.CreateBuilder(args);

// Lab 35: telemetry, health endpoints and service discovery — the same in every ShopFlow host.
builder.AddServiceDefaults();

// Lab 27 — the Bootstrapper: ONE deployable that composes the modules. Each module registers itself; the modules only
// know each other's public Contracts. A connection string (Lab 16) switches Ordering and Inventory to EF Core +
// PostgreSQL — the same database, but each in its own schema with its own DbContext and migrations.
var connectionString = builder.Configuration.GetConnectionString("ShopFlow");
var rabbitMq = builder.Configuration.GetConnectionString("RabbitMq");

// Lab 35: Inventory in this process (the modular monolith) or as its own service — configuration decides.
var inventory = InventoryDeployment.From(builder.Configuration, hasMessageBroker: rabbitMq is not null);

builder.Services.AddCatalogModule();
if (inventory.ServiceAddress is { } inventoryService)
    builder.Services.AddRemoteInventory(new RemoteInventoryOptions(inventoryService));
else
    builder.Services.AddInventoryModule(connectionString);
// Lab 30: payment providers, each behind its own Anti-Corruption Layer. Secrets come from configuration
// (dotnet user-secrets / environment variables Payments__SaoPay__SecretKey…) — never from appsettings in git.
builder.Services.AddOrderingModule(connectionString, PaymentProviders(builder.Configuration));
// Lab 36: the Loyalty context — its own schema, hears Ordering's paid/refunded orders, tells Ordering about tier changes.
builder.Services.AddLoyaltyModule(connectionString);

// Lab 29 — Wolverine carries the integration events between modules. Ordering publishes to its RabbitMQ exchange
// through Wolverine's durable OUTBOX (same PostgreSQL transaction as the order); Inventory consumes its own queue through
// the durable INBOX, with retries and a dead-letter queue. No RabbitMq connection string → local in-process queues.
var messaging = new MessagingSettings(connectionString, rabbitMq);
builder.UseWolverine(opts =>
{
    opts.UseShopFlowMessaging(messaging)
        .PublishOrderingEvents(messaging)
        .RunOrderFulfilment(messaging)
        .FollowMembershipTiers(messaging)   // Lab 36: Ordering's copy of the tier
        .RunLoyalty(messaging);             // Lab 36
    // Lab 35: a remote Inventory consumes its command queue itself — this process only sends to it.
    if (!inventory.IsRemote) opts.ConsumeInventoryCommands(messaging);
});

// Lab 19: every error the API returns is RFC 9457 Problem Details — expected ones (Results), unexpected ones
// (exceptions → UnexpectedExceptionHandler) and bare status codes (404 of an unknown route → UseStatusCodePages).
builder.Services.AddProblemDetails();
// Lab 34: the strangler facade in front of the legacy app (Lab 00) — see Strangler/StranglerEndpoints.cs.
builder.Services.AddStranglerFacade(builder.Configuration);
builder.Services.AddExceptionHandler<UnexpectedExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment() && app.Services.GetService<IServiceScopeFactory>() is { } scopes)
{
    // Development only: bring the local database to the latest migration. Production runs migrations in the pipeline.
    await using var scope = scopes.CreateAsyncScope();
    // Each module prepares its own schema — independently of the others. Lab 32: Inventory's is Marten's event store
    // (tables created by Marten, demo stock written as the first events of its streams); Ordering's is EF Core.
    await scope.ServiceProvider.PrepareInventoryStoreAsync();
    await scope.ServiceProvider.PrepareLoyaltyStoreAsync();   // Lab 36
    if (scope.ServiceProvider.GetService<OrderingDbContext>() is { } ordering)
        await ordering.Database.MigrateAsync();
}

// Lab 19: versioned, thin endpoint groups. A breaking change to the contract → /api/v2, while v1 keeps working.
var v1 = app.MapGroup("/api/v1");
v1.MapOrderEndpoints();
v1.MapCustomerEndpoints();
v1.MapPromotionEndpoints();
v1.MapLoyaltyEndpoints();   // Lab 36
if (!inventory.IsRemote) v1.MapInventoryEndpoints();   // Lab 35: otherwise the Inventory service serves them
v1.MapPaymentEndpoints();

// Lab 34: the legacy contract (/api/products, /api/orders…), forwarded to the legacy app or intercepted capability by capability.
app.MapStranglerFacade();
app.MapDefaultEndpoints();   // Lab 35: /health and /alive (Development)

app.Run();

static PaymentProviderOptions PaymentProviders(IConfiguration configuration)
{
    var saoPay = configuration.GetSection("Payments:SaoPay");
    var viXanh = configuration.GetSection("Payments:ViXanh");
    return new PaymentProviderOptions(
        saoPay["SecretKey"] is { Length: > 0 } saoPaySecret
            ? new SaoPayOptions(saoPay["MerchantCode"] ?? "", saoPaySecret,
                saoPay["ApiBaseUrl"] is { Length: > 0 } url ? new Uri(url) : null)
            : null,
        viXanh["SecretKey"] is { Length: > 0 } viXanhSecret ? new ViXanhOptions(viXanhSecret) : null);
}

/// <summary>Visible to WebApplicationFactory&lt;Program&gt; in the API tests.</summary>
public partial class Program;
