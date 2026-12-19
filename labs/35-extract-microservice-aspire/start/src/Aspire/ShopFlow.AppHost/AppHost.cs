// Lab 35 — ShopFlow as a DISTRIBUTED application: two services, their databases and the broker between them.
// `dotnet run` here starts everything (containers included) and opens the Aspire dashboard: resources, logs,
// traces across both services, metrics.
var builder = DistributedApplication.CreateBuilder(args);

// One PostgreSQL SERVER, two DATABASES: database per service. Ordering cannot join Inventory's tables any more —
// there is no connection string that reaches both.
var postgres = builder.AddPostgres("postgres");
var ordering = postgres.AddDatabase("shopflow");
var inventoryDb = postgres.AddDatabase("inventorydb", databaseName: "inventory");   // a resource name is unique

var rabbitMq = builder.AddRabbitMQ("rabbitmq").WithManagementPlugin();

// Injected as ConnectionStrings__inventorydb and ConnectionStrings__rabbitmq.
var inventory = builder.AddDotnetProject("inventory", "../../Services/ShopFlow.Inventory.Service/ShopFlow.Inventory.Service.csproj")
    .WithReference(inventoryDb).WaitFor(inventoryDb)
    .WithReference(rabbitMq).WaitFor(rabbitMq)
    .WithHttpHealthCheck("/health");   // "healthy" = its /health says so — what WaitFor(inventory) waits for

// The legacy app of Lab 00 still runs behind the strangler facade (forwarded only: the stock gate needs Inventory
// in process, see InventoryDeployment).
var legacy = builder.AddDotnetProject("legacy", "../../Legacy/ShopFlow.Legacy/ShopFlow.Legacy.csproj");

builder.AddDotnetProject("api", "../../ShopFlow.Bootstrapper/ShopFlow.Bootstrapper.csproj")
    .WithReference(ordering).WaitFor(ordering)
    .WithReference(rabbitMq).WaitFor(rabbitMq)
    // TODO Lab 35 (5): make the API use the Inventory SERVICE: .WithReference(inventory).WaitFor(inventory) and
    //   .WithEnvironment("Inventory__BaseAddress", "http://inventory") (service discovery resolves the name).
    //   Without it the API silently runs its own in-process Inventory — on ITS database. (Docker test.)
    .WithReference(legacy)
    .WithEnvironment("Strangler__LegacyBaseAddress", "http://legacy")
    .WithEnvironment("Strangler__Stock", "Legacy")
    .WithHttpHealthCheck("/health");

builder.Build().Run();

/// <summary>For DistributedApplicationTestingBuilder.CreateAsync&lt;Program&gt;() in the AppHost tests.</summary>
public partial class Program;
