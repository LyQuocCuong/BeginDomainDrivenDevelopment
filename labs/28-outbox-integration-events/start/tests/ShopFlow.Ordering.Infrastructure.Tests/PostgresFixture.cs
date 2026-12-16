using ShopFlow.Inventory.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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

    /// <summary>Lab 27: Ordering's use cases call the Inventory module, whose tables live in its own schema.</summary>
    public InventoryDbContext NewInventoryDbContext() =>
        new((DbContextOptions<InventoryDbContext>)InventoryDbContext.Configure(new DbContextOptionsBuilder<InventoryDbContext>(), ConnectionString).Options);

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        // The same migrations the API applies — they are tested too. Each module migrates its own schema.
        await using (var inventory = NewInventoryDbContext())
            await inventory.Database.MigrateAsync();
        await using var db = NewDbContext();
        await db.Database.MigrateAsync();
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
