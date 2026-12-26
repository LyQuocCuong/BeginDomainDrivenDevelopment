using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace ShopFlow.Microservices.Tests;

/// <summary>
/// Lab 35 — ShopFlow as TWO processes (here: two hosts in one test process, as far apart as they can be): the API
/// (Ordering + Catalog) and the Inventory service. One PostgreSQL server, two DATABASES; one RabbitMQ between them;
/// HTTP for the advisory stock check — through a <see cref="Network"/> the test can cut.
/// </summary>
public sealed class TwoServices : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-alpine").Build();

    public InventoryService Inventory { get; private set; } = null!;
    public ApiWithRemoteInventory Api { get; private set; } = null!;
    public Network Network { get; private set; } = null!;
    public string OrderingDatabase { get; private set; } = "";
    public string InventoryDatabase { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());
        OrderingDatabase = await CreateDatabaseAsync("shopflow");
        InventoryDatabase = await CreateDatabaseAsync("inventory");

        Inventory = await StartInventoryAsync();
        Network = new Network(Inventory.Server.CreateHandler());
        Api = new ApiWithRemoteInventory(() => Network, new Dictionary<string, string?>
        {
            ["ConnectionStrings:ShopFlow"] = OrderingDatabase,
            ["ConnectionStrings:RabbitMq"] = _rabbitMq.GetConnectionString(),
        });
        await using var scope = Api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OrderingDbContext>().Database.MigrateAsync();
    }

    /// <summary>A NEW instance of the Inventory service on the same database and broker (a deploy, a crash and restart…).</summary>
    public async Task<InventoryService> StartInventoryAsync()
    {
        var inventory = new InventoryService(new Dictionary<string, string?>
        {
            ["ConnectionStrings:inventorydb"] = InventoryDatabase,
            ["ConnectionStrings:rabbitmq"] = _rabbitMq.GetConnectionString(),
        });
        await using var scope = inventory.Services.CreateAsyncScope();
        await scope.ServiceProvider.PrepareInventoryStoreAsync();
        return inventory;
    }

    public async Task RestartInventoryAsync(Func<Task> whileItIsDown)
    {
        Network.InventoryIsDown = true;
        await Inventory.DisposeAsync();
        await whileItIsDown();
        Inventory = await StartInventoryAsync();
        Network.Reconnect(Inventory.Server.CreateHandler());
        Network.InventoryIsDown = false;
    }

    private async Task<string> CreateDatabaseAsync(string name)
    {
        await using var connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
        await create.ExecuteNonQueryAsync();
        return new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString()) { Database = name }.ConnectionString;
    }

    public async Task<IReadOnlyList<string>> SchemasOfAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var query = new NpgsqlCommand(
            "SELECT schema_name FROM information_schema.schemata WHERE schema_name NOT LIKE 'pg_%' AND schema_name <> 'information_schema'", connection);
        var schemas = new List<string>();
        await using var reader = await query.ExecuteReaderAsync();
        while (await reader.ReadAsync()) schemas.Add(reader.GetString(0));
        return schemas;
    }

    public async ValueTask DisposeAsync()
    {
        await Api.DisposeAsync();
        await Inventory.DisposeAsync();
        await _postgres.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }
}
