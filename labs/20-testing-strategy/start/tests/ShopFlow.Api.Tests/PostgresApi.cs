using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopFlow.Infrastructure.Persistence.EfCore;
using Testcontainers.PostgreSql;

namespace ShopFlow.Api.Tests;

/// <summary>
/// Lab 20 — the top of the pyramid: the REAL API (routing, JSON, Problem Details, pipeline, EF Core mapping, SQL,
/// migrations, xmin concurrency) against a REAL PostgreSQL in a throw-away container. Few tests, slow, but they catch
/// what no fake can: an untranslatable query, a missing migration, a constraint, a race.
/// </summary>
public sealed class PostgresApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // TODO Lab 20: without a connection string the API silently runs on the in-memory adapters.
        //   Give it the container's: builder.UseSetting("ConnectionStrings:ShopFlow", _postgres.GetConnectionString());
    }

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        // TODO Lab 20: the container is an EMPTY database. Apply the SAME migrations as production (they seed the demo
        //   customers too): create a scope from Services, resolve ShopFlowDbContext, await db.Database.MigrateAsync().
        //   (Program.cs only migrates in Development — the tests run as "Testing".)
        _ = typeof(ShopFlowDbContext);
    }

    public new async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresApiCollection : ICollectionFixture<PostgresApi>
{
    public const string Name = "postgres-api";
}
