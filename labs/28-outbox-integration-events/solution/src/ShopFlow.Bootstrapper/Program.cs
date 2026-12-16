using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.Bootstrapper.Endpoints;
using ShopFlow.Bootstrapper.Errors;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

var builder = WebApplication.CreateBuilder(args);

// Lab 27 — the Bootstrapper: ONE deployable that composes the modules. Each module registers itself; the modules only
// know each other's public Contracts. A connection string (Lab 16) switches Ordering and Inventory to EF Core +
// PostgreSQL — the same database, but each in its own schema with its own DbContext and migrations.
var connectionString = builder.Configuration.GetConnectionString("ShopFlow");

// Lab 28: how often the outbox relay polls (default 2 s). The API tests poll every 50 ms to stay fast.
if (builder.Configuration.GetValue<int?>("Outbox:PollingIntervalMs") is { } pollingMs)
    builder.Services.AddSingleton(OutboxOptions.Default with { PollingInterval = TimeSpan.FromMilliseconds(pollingMs) });

builder.Services.AddCatalogModule();
builder.Services.AddInventoryModule(connectionString);
builder.Services.AddOrderingModule(connectionString);

// Lab 19: every error the API returns is RFC 9457 Problem Details — expected ones (Results), unexpected ones
// (exceptions → UnexpectedExceptionHandler) and bare status codes (404 of an unknown route → UseStatusCodePages).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<UnexpectedExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment() && app.Services.GetService<IServiceScopeFactory>() is { } scopes)
{
    // Development only: bring the local database to the latest migration. Production runs migrations in the pipeline.
    await using var scope = scopes.CreateAsyncScope();
    // Each module migrates its own schema, in its own history table — independently of the others.
    if (scope.ServiceProvider.GetService<InventoryDbContext>() is { } inventory)
        await inventory.Database.MigrateAsync();
    if (scope.ServiceProvider.GetService<OrderingDbContext>() is { } ordering)
        await ordering.Database.MigrateAsync();
}

// Lab 19: versioned, thin endpoint groups. A breaking change to the contract → /api/v2, while v1 keeps working.
var v1 = app.MapGroup("/api/v1");
v1.MapOrderEndpoints();
v1.MapCustomerEndpoints();
v1.MapPromotionEndpoints();
v1.MapInventoryEndpoints();

app.Run();

/// <summary>Visible to WebApplicationFactory&lt;Program&gt; in the API tests.</summary>
public partial class Program;
