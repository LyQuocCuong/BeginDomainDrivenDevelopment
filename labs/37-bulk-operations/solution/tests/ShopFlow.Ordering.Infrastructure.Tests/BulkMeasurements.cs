using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Catalog;
using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Orders.Marketplace;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.Ordering.Domain.Orders;
using ShopFlow.Ordering.Infrastructure.Fulfilment;
using ShopFlow.Ordering.Infrastructure.Messaging;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;
using Wolverine;

namespace ShopFlow.Ordering.Infrastructure.Tests;

/// <summary>
/// Lab 37 — how long do the levels take HERE? Prints a table and asserts nothing: times depend on the machine. Not part of
/// the normal run; ask for it:
/// <code>dotnet run --project tests/ShopFlow.Ordering.Infrastructure.Tests -- -explicit only -class "*BulkMeasurements" -showLiveOutput</code>
/// </summary>
[Collection(PostgresCollection.Name)]
public class BulkMeasurements(PostgresFixture postgres, ITestOutputHelper output)
{
    private static readonly DateTimeOffset Now = new(1990, 1, 10, 0, 0, 0, TimeSpan.Zero);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<IHost> StartAsync()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Testing" });
        builder.Logging.ClearProviders();
        builder.Services.AddCatalogModule().AddInventoryModule(postgres.ConnectionString).AddOrderingModule(postgres.ConnectionString)
            .AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        var settings = new MessagingSettings(postgres.ConnectionString);
        builder.UseWolverine(opts => opts.UseShopFlowMessaging(settings).PublishOrderingEvents(settings).RunOrderFulfilment(settings).ConsumeInventoryCommands(settings));
        var host = builder.Build();
        await host.StartAsync(Ct);
        return host;
    }

    private async Task Measure(string what, Func<Task> act)
    {
        var watch = Stopwatch.StartNew();
        var commands = await RoundTrips.CountAsync(act);
        output.WriteLine($"{what,-42} {watch.ElapsedMilliseconds,7:N0} ms {commands,6:N0} commands");
    }

    private async Task<List<Guid>> Overdue(int count)
    {
        await using var db = postgres.NewDbContext();
        var orders = Enumerable.Range(0, count).Select(_ => OrderBuilder.AnOrder().PlacedAt(Now.AddHours(-30)).Build()).ToList();
        db.Orders.AddRange(orders);
        await db.SaveChangesAsync(Ct);
        return [.. orders.Select(o => o.Id.Value)];
    }

    [Fact(Explicit = true)]
    public async Task Cancel_1000_orders()
    {
        const int count = 1_000;
        using var host = await StartAsync();
        var dispatcher = host.Services.GetRequiredService<IIsolatedDispatcher>();
        await dispatcher.SendInChunksAsync(await Overdue(200), 20, ids => new CancelOverdueChunkCommand(ids), Ct);   // warm-up

        foreach (var chunk in new[] { 1, 10, 100 })
        {
            var ids = await Overdue(count);
            await Measure($"cancel {count}, chunks of {chunk}", () =>
                dispatcher.SendInChunksAsync(ids, chunk, items => new CancelOverdueChunkCommand(items), Ct));
        }

        var all = (await Overdue(count)).Select(id => new OrderId(id)).ToList();
        await using var db = postgres.NewDbContext();
        await Measure($"cancel {count}, one UPDATE (no events!)", () => db.Orders
            .Where(o => all.Contains(o.Id) && o.Status == OrderStatus.AwaitingPayment)
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, OrderStatus.Cancelled), Ct));
    }

    [Fact(Explicit = true)]
    public async Task Import_1000_orders_and_stage_10000_rows()
    {
        using var host = await StartAsync();
        var dispatcher = host.Services.GetRequiredService<IIsolatedDispatcher>();
        var account = CustomerMother.Unique("A Marketplace");
        await using (var db = postgres.NewDbContext())
        {
            db.Customers.Add(account);
            await db.SaveChangesAsync(Ct);
        }
        List<MarketplaceOrderRow> File(int rows) =>
            [.. Enumerable.Range(1, rows).Select(i => new MarketplaceOrderRow($"NO-{i}", "buyer@example.com", [new PlaceOrderLine("CASE-01", 1, 120_000m)]))];
        async Task<Guid> Receive(string marketplace, int rows) =>
            (await dispatcher.SendInOwnScopeAsync(new ReceiveMarketplaceFileCommand(marketplace, account.Id.Value, File(rows)), Ct)).ShouldSucceed();
        Task Import(Guid id, int rows, int chunk) => dispatcher.SendInChunksAsync(
            Enumerable.Range(1, rows), chunk, items => new ImportMarketplaceChunkCommand(id, items), Ct);

        await Import(await Receive("warm-up", 200), 200, 20);
        foreach (var chunk in new[] { 1, 10, 100 })
        {
            var id = await Receive($"measure-{chunk}", 1_000);
            await Measure($"import 1000, chunks of {chunk}", () => Import(id, 1_000, chunk));
        }

        await Measure("stage 10000 rows, COPY", () => Receive("measure-copy", 10_000));
        await Measure("stage 10000 rows, AddRange + SaveChanges", async () =>
        {
            await using var db = postgres.NewDbContext();
            var import = new MarketplaceImport { Id = Guid.CreateVersion7(), Marketplace = "measure-ef", Account = account.Id, ReceivedAt = Now };
            db.Add(import);
            db.AddRange(File(10_000).Select((row, i) => new MarketplaceImportRow
            {
                ImportId = import.Id, RowNo = i + 1, OrderNo = row.OrderNo, Payload = System.Text.Json.JsonSerializer.Serialize(row),
            }));
            await db.SaveChangesAsync(Ct);
        });
    }
}
