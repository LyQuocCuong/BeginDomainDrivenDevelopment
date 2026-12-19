using Marten;
using ShopFlow.Inventory.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Messaging;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;
using Testcontainers.PostgreSql;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// ONE throw-away PostgreSQL container for the whole test collection (Docker must be running).
/// A real database, not EF's in-memory provider: mapping mistakes, constraints and SQL translation fail HERE,
/// not in production (Lab 20 explains why).
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    public OrderingDbContext NewDbContext(params IInterceptor[] interceptors) =>
        new((DbContextOptions<OrderingDbContext>)OrderingDbContext.Configure(new DbContextOptionsBuilder<OrderingDbContext>(), ConnectionString)
            .AddInterceptors(interceptors).Options);

    /// <summary>
    /// Lab 27: Ordering's use cases call the Inventory module, whose tables live in its own schema.
    /// Lab 32: Inventory's store is Marten's event store (dispose it after use).
    /// </summary>
    public IDocumentStore NewInventoryStore() => DocumentStore.For(opts => InventoryEventStore.Configure(opts, ConnectionString));

    private readonly List<AsyncServiceScope> _scopes = [];
    private IHost? _wolverine;

    /// <summary>
    /// Lab 29: a unit of work over <paramref name="db"/>, with Wolverine's outbox enrolled in its transaction — the way
    /// the API builds it. Wolverine (persisting to this database's "wolverine" schema) runs in the fixture for that.
    /// </summary>
    public EfUnitOfWork UnitOfWork(OrderingDbContext db, IDomainEventDispatcher events) => new(db, events, new(), Outbox());

    /// <summary>Wolverine's EF Core outbox, for compositions without a Wolverine host of their own.</summary>
    public IDbContextOutbox Outbox()
    {
        var scope = _wolverine!.Services.CreateAsyncScope();
        lock (_scopes) _scopes.Add(scope);
        return scope.ServiceProvider.GetRequiredService<IDbContextOutbox>();
    }

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        // The same migrations the API applies — they are tested too. Each module migrates its own schema.
        using (var inventory = NewInventoryStore())
            await InventoryEventStore.PrepareAsync(inventory);   // Lab 32: the event store tables + demo stock events
        await using (var db = NewDbContext())
            await db.Database.MigrateAsync();

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Testing" });
        builder.Logging.ClearProviders();
        builder.UseWolverine(opts => opts.UseShopFlowMessaging(new MessagingSettings(ConnectionString)));
        _wolverine = builder.Build();
        await _wolverine.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var scope in _scopes)
            await scope.DisposeAsync();
        if (_wolverine is not null)
        {
            await _wolverine.StopAsync();
            _wolverine.Dispose();
        }
        await _container.DisposeAsync();
    }
}

public static class WolverineOutboxRegistration
{
    /// <summary>Lab 29: EfUnitOfWork needs Wolverine's outbox; the fixture's Wolverine runtime provides it.</summary>
    public static IServiceCollection AddWolverineOutboxOf(this IServiceCollection services, PostgresFixture postgres) =>
        services.AddScoped(_ => postgres.Outbox());
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
