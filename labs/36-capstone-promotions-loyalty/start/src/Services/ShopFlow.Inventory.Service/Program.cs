using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.BuildingBlocks.Web;
using ShopFlow.Inventory.Api;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.ServiceDefaults;
using Wolverine;

var builder = WebApplication.CreateBuilder(args);

// Lab 35 — the Inventory SERVICE. Nothing here is new code: the module (Lab 27–33) is the same; it simply gets its
// own process, its own DATABASE ("inventory", connection string "inventorydb" — database per service: nobody else can join its tables, by
// construction now, not by discipline) and its own deploy. It talks to the rest of ShopFlow in two ways only:
//   * HTTP — its public API (stock levels, the availability check that Ordering's checkout asks);
//   * RabbitMQ — the commands of the order fulfilment saga (ReserveStock…) and its replies. Unchanged since Lab 31.
builder.AddServiceDefaults();

var connectionString = builder.Configuration.GetConnectionString("inventorydb");
builder.Services.AddInventoryModule(connectionString);

var messaging = new MessagingSettings(connectionString, builder.Configuration.GetConnectionString("rabbitmq"));
builder.UseWolverine(opts => opts
    .UseShopFlowMessaging(messaging)
    .ConsumeInventoryCommands(messaging));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<UnexpectedExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.PrepareInventoryStoreAsync();   // Marten's tables + demo stock (idempotent)
}

app.MapGroup("/api/v1").MapInventoryEndpoints();
app.MapDefaultEndpoints();

app.Run();

namespace ShopFlow.Inventory.Service
{
    /// <summary>For WebApplicationFactory in the tests (every web app's generated Program is public since .NET 10).</summary>
    public sealed class InventoryServiceEntryPoint;
}
