using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ShopFlow.Infrastructure.Persistence.EfCore;
using Testcontainers.PostgreSql;

namespace ShopFlow.Infrastructure.Tests;

/// <summary>
/// ONE throw-away PostgreSQL container for the whole test collection (Docker must be running).
/// A real database, not EF's in-memory provider: mapping mistakes, constraints and SQL translation fail HERE,
/// not in production (Lab 20 explains why).
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    public ShopFlowDbContext NewDbContext(params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<ShopFlowDbContext>().UseNpgsql(ConnectionString).AddInterceptors(interceptors).Options);

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await using var db = NewDbContext();
        await db.Database.MigrateAsync();   // the same migrations the API applies — they are tested too
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
