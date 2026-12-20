using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Loyalty.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace ShopFlow.Api.Tests;

/// <summary>
/// Lab 20 — the top of the pyramid: the REAL API (routing, JSON, Problem Details, pipeline, EF Core mapping, SQL,
/// migrations, xmin concurrency) against a REAL PostgreSQL in a throw-away container. Few tests, slow, but they catch
/// what no fake can: an untranslatable query, a missing migration, a constraint, a race.
/// Lab 29: and a REAL RabbitMQ — Ordering's events leave through Wolverine's outbox to the ordering.events exchange and
/// reach Inventory through its queue, exactly as in production.
/// </summary>
public sealed class PostgresApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-alpine").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // The same switch production uses (Lab 16): a connection string → EF Core + PostgreSQL adapters.
        builder.UseSetting("ConnectionStrings:ShopFlow", _postgres.GetConnectionString());
        builder.UseSetting("ConnectionStrings:RabbitMq", _rabbitMq.GetConnectionString());   // Lab 29: modules talk via RabbitMQ
    }

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());

        // The SAME migrations as production — including the seeded demo customers.
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.PrepareInventoryStoreAsync();   // Lab 32: Marten's event store + demo stock events
        await scope.ServiceProvider.PrepareLoyaltyStoreAsync();     // Lab 36: Loyalty's own schema and migrations
        await scope.ServiceProvider.GetRequiredService<OrderingDbContext>().Database.MigrateAsync();    // one schema per module
    }

    public new async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresApiCollection : ICollectionFixture<PostgresApi>
{
    public const string Name = "postgres-api";
}
