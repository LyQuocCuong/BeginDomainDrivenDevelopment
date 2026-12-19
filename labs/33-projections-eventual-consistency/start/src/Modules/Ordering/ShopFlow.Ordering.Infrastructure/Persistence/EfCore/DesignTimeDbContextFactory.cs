using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

/// <summary>
/// Used only by `dotnet ef migrations add …` so the tool does not have to start the API.
/// Local demo database from docker-compose.yml (never a real secret).
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<OrderingDbContext>
{
    public const string LocalConnectionString =
        "Host=localhost;Port=5433;Database=shopflow;Username=shopflow;Password=shopflow_dev";

    public OrderingDbContext CreateDbContext(string[] args) =>
        new((DbContextOptions<OrderingDbContext>)OrderingDbContext.Configure(new DbContextOptionsBuilder<OrderingDbContext>(), LocalConnectionString).Options);
}
